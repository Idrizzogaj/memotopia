import { BadRequestException, ConflictException, Injectable, InternalServerErrorException, OnModuleDestroy, OnModuleInit } from '@nestjs/common';
import { InjectConnection } from '@nestjs/typeorm';
import { Connection, EntityManager } from 'typeorm';
import { createHash } from 'crypto';
import { PushProvider } from './push-provider';

export interface PushRegistration {
    installation: string; proof: string; revision: number; token: string;
    platform: 'ios' | 'android'; environment: 'sandbox' | 'production'; foreground: boolean;
}
export function hashPushValue(value: string): string { return createHash('sha256').update(value).digest('hex'); }
export function validatePushBinding(body: PushRegistration, unregister = false): void {
    if (!body || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(body.installation || '') ||
        !/^[0-9a-f]{64}$/.test(body.proof || '') || !Number.isSafeInteger(body.revision) || body.revision < 1)
        throw new BadRequestException('Invalid push installation');
    if (unregister) return;
    if (!['ios', 'android'].includes(body.platform) || !['sandbox', 'production'].includes(body.environment) || typeof body.foreground !== 'boolean' ||
        (body.platform === 'android' && body.environment !== 'production') || typeof body.token !== 'string' ||
        (body.platform === 'ios' ? !/^[0-9a-f]{32,512}$/.test(body.token) : !/^[A-Za-z0-9_:\-\.]{20,4096}$/.test(body.token)))
        throw new BadRequestException('Invalid push token');
}
@Injectable()
export class PushService implements OnModuleInit, OnModuleDestroy {
    private timer: ReturnType<typeof setInterval>; private busy = false;
    constructor(@InjectConnection() private connection: Connection, private provider: PushProvider) {}
    onModuleInit(): void {
        if (process.env.PUSH_ENABLED === 'true') this.timer = setInterval(() => { this.drain().catch(() => undefined); }, 5000);
    }
    onModuleDestroy(): void { if (this.timer) clearInterval(this.timer); }
    async prepare(body: PushRegistration): Promise<{ prepared: boolean }> {
        validatePushBinding(body, true);
        try {
            await this.connection.query(`INSERT INTO push_device (id,"proofHash",revision,"userId",platform,environment,token,"tokenHash")
                VALUES ($1,$2,0,NULL,'ios','production','',$3) ON CONFLICT (id) DO NOTHING`,
                [body.installation, hashPushValue(body.proof), hashPushValue('revoked:' + body.installation)]);
            const rows = await this.connection.query('SELECT "proofHash" FROM push_device WHERE id=$1', [body.installation]);
            if (!rows.length || rows[0].proofHash !== hashPushValue(body.proof)) throw new ConflictException('Push installation unavailable');
            return { prepared: true };
        } catch (error) {
            if (error instanceof ConflictException) throw error;
            throw new InternalServerErrorException('Push preparation unavailable');
        }
    }
    async register(user: number, body: PushRegistration): Promise<{ registered: boolean }> {
        validatePushBinding(body);
        return this.connection.transaction(async manager => {
            await manager.query('SELECT pg_advisory_xact_lock(hashtext($1))', ['push:' + body.installation]);
            const rows = await manager.query('SELECT * FROM push_device WHERE id=$1 FOR UPDATE', [body.installation]);
            const row = rows[0], proof = hashPushValue(body.proof);
            if (!row) throw new ConflictException('Prepare push installation first');
            if (row && row.proofHash !== proof) throw new ConflictException('Push installation unavailable');
            if (row && (Number(row.revision) > body.revision || Number(row.revision) === body.revision && row.userId !== user)) return { registered: false };
            const tokenHash = hashPushValue(body.platform + ':' + body.environment + ':' + body.token);
            // Possession of a refreshed provider token transfers that token away from an obsolete installation.
            await manager.query('DELETE FROM push_device WHERE "tokenHash"=$1 AND id<>$2', [tokenHash, body.installation]);
            const saved = await manager.query(`INSERT INTO push_device (id,"proofHash",revision,"userId",platform,environment,token,"tokenHash","foregroundUntil")
                VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9) ON CONFLICT (id) DO UPDATE SET revision=$3,"userId"=$4,platform=$5,environment=$6,
                token=$7,"tokenHash"=$8,"foregroundUntil"=$9,"updatedAt"=now()
                WHERE push_device."proofHash"=$2 AND push_device.revision<=$3 AND (push_device.revision<$3 OR push_device."userId"=$4) RETURNING id`,
                [body.installation, proof, body.revision, user, body.platform, body.environment, body.token, tokenHash, body.foreground ? Date.now() + 45000 : 0]);
            return { registered: saved.length === 1 };
        }).catch(error => {
            if (error instanceof ConflictException) throw error;
            // Database errors can contain the original SQL parameters. Do not send tokens to error reporting.
            throw new InternalServerErrorException('Push registration unavailable');
        });
    }
    async unregister(body: PushRegistration): Promise<{ registered: boolean }> {
        validatePushBinding(body, true);
        // The installation proof can only revoke. This still works after the login JWT has expired.
        await this.connection.transaction(async manager => {
            await manager.query('SELECT pg_advisory_xact_lock(hashtext($1))', ['push:' + body.installation]);
            await manager.query(`UPDATE push_device
            SET "userId"=NULL,revision=$3,token='',"tokenHash"=$4,"foregroundUntil"=0,"updatedAt"=now()
            WHERE id=$1 AND "proofHash"=$2 AND revision<=$3`,
                [body.installation, hashPushValue(body.proof), body.revision, hashPushValue('revoked:' + body.installation)]);
        }).catch(() => { throw new InternalServerErrorException('Push revocation unavailable'); });
        return { registered: false };
    }
    async enqueue(manager: EntityManager, user: number, sender: number, kind: string, battle: number, event: string): Promise<void> {
        if (process.env.PUSH_ENABLED !== 'true') return;
        const now = Date.now();
        await manager.query(`INSERT INTO push_job ("eventKey","userId","senderId","deviceId",revision,kind,"battleId","nextAt","expiresAt")
            SELECT $1,$2,$3,id,revision,$4,$5,$6,$7 FROM push_device WHERE "userId"=$2 AND "updatedAt">now()-interval '60 days'
            ON CONFLICT ("eventKey","deviceId") DO NOTHING`, [event, user, sender, kind, battle, now, now + 86400000]);
    }
    async legacyResult(user: number, sender: number, challenge: number): Promise<void> {
        // Legacy matches no longer accept invitations, but outstanding rounds can still be answered.
        await this.connection.transaction(manager => this.enqueue(manager, user, sender, 'result', challenge, 'legacy:' + challenge + ':result:' + user));
    }
    async drain(): Promise<void> {
        if (this.busy || process.env.PUSH_ENABLED !== 'true') return;
        this.busy = true;
        try {
            await this.connection.query('DELETE FROM push_job WHERE "expiresAt"<$1', [Date.now() - 86400000]);
            await this.connection.query('DELETE FROM push_device WHERE "updatedAt"<now()-interval \'90 days\'');
            // A short database claim lets another server instance safely run the same worker.
            const claimed = await this.connection.transaction(manager => manager.query(`UPDATE push_job SET "nextAt"=$1,attempts=attempts+1 WHERE id IN (
                SELECT id FROM push_job WHERE "finishedAt" IS NULL AND "nextAt"<=$2 ORDER BY id FOR UPDATE SKIP LOCKED LIMIT 4) RETURNING *`, [Date.now() + 120000, Date.now()]));
            // TypeORM0.2 returns [rows, affectedCount] for UPDATE ... RETURNING.
            const jobs = Array.isArray(claimed[0]) ? claimed[0] : claimed;
            for (const job of jobs) await this.deliver(job);
        } finally { this.busy = false; }
    }
    private async deliver(job: any): Promise<void> {
        const now = Date.now();
        const rows = await this.connection.query(`SELECT d.* FROM push_device d WHERE d.id=$1 AND d."userId"=$2 AND d.revision=$3
            AND NOT EXISTS (SELECT 1 FROM player_block WHERE ("ownerId"=$2 AND "targetId"=$4) OR ("ownerId"=$4 AND "targetId"=$2))`,
            [job.deviceId, job.userId, job.revision, job.senderId]);
        const device = rows[0];
        let relevant = !!device && Number(job.expiresAt) > now && job.attempts <= 6;
        if (relevant && !String(job.eventKey).startsWith('legacy:')) {
            const battles = await this.connection.query('SELECT state FROM sprint_battle WHERE id=$1', [job.battleId]);
            const state = battles[0] && battles[0].state;
            relevant = !!state && (job.kind === 'invitation' ? state.invitation === 'pending' && state.invitationExpires > now :
                job.kind === 'accepted' || job.kind === 'turn' ? state.invitation === 'accepted' && !state.done :
                job.kind === 'declined' ? state.invitation === 'declined' : !!state.done && state.invitation === 'accepted');
        }
        if (!relevant) {
            await this.connection.query('UPDATE push_job SET "finishedAt"=$2 WHERE id=$1', [job.id, now]); return;
        }
        const leases = await this.connection.query('SELECT MAX("foregroundUntil") AS until FROM push_device WHERE "userId"=$1', [job.userId]);
        if (Number(leases[0] && leases[0].until) > now) {
            // A killed app cannot send a final heartbeat. Defer until its lease expires instead of losing the event.
            await this.connection.query('UPDATE push_job SET "nextAt"=$2,attempts=attempts-1 WHERE id=$1', [job.id, Number(leases[0].until) + 1000]); return;
        }
        const result = await this.provider.send(device, { id: String(job.id), kind: job.kind, expiresAt: Number(job.expiresAt) });
        if (result === 'invalid') {
            await this.connection.query('UPDATE push_device SET "userId"=NULL,token=\'\' WHERE id=$1 AND "tokenHash"=$2 AND revision=$3', [device.id, device.tokenHash, job.revision]);
            await this.connection.query('UPDATE push_job SET "finishedAt"=$2 WHERE id=$1', [job.id, now]);
        }
        else if (result === 'sent') await this.connection.query('UPDATE push_job SET "finishedAt"=$2 WHERE id=$1', [job.id, now]);
        else await this.connection.query('UPDATE push_job SET "nextAt"=$2 WHERE id=$1', [job.id, now + Math.min(3600000, Math.pow(2, job.attempts) * 30000)]);
    }
}
