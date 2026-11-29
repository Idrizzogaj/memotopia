import { Injectable } from '@nestjs/common';
import { readFileSync } from 'fs';
import { createSign } from 'crypto';
import * as http2 from 'http2';
import * as https from 'https';
import { OutgoingHttpHeaders } from 'http';

export type DeliveryResult = 'sent' | 'invalid' | 'retry' | 'unconfigured';
export interface PushTarget { platform: string; environment: string; token: string; revision: string; }
export interface PushMessage { id: string; kind: string; expiresAt: number; }
const bodies: { [kind: string]: string } = {
    invitation: 'A new memory challenge is waiting for you.',
    accepted: 'Your challenge was accepted. Ready when you are!',
    declined: 'Your challenge invitation has been answered.',
    turn: 'Your next challenge is ready.',
    result: 'Your challenge result is ready.',
};
export function pushBody(kind: string): string { return bodies[kind] || 'Open Memotopia to see your challenges.'; }
function base64url(value: string | Buffer): string {
    return Buffer.from(value).toString('base64').replace(/=/g, '').replace(/\+/g, '-').replace(/\//g, '_');
}
export function signedJwt(header: object, claims: object, key: string, algorithm: string): string {
    const input = base64url(JSON.stringify(header)) + '.' + base64url(JSON.stringify(claims));
    const signer = createSign(algorithm); signer.update(input); signer.end();
    let signature = signer.sign(key);
    if (algorithm === 'SHA256') {
        // P-256 DER -> fixed-width JOSE R||S, compatible with Node12 and its older type definitions.
        if (signature[0] !== 0x30 || signature[1] !== signature.length - 2 || signature[2] !== 2) throw new Error('Invalid ECDSA signature');
        const rLength = signature[3], sOffset = 4 + rLength;
        if (signature[sOffset] !== 2) throw new Error('Invalid ECDSA signature');
        const component = (offset: number, length: number): Buffer => {
            const start = length === 33 && signature[offset] === 0 ? offset + 1 : offset;
            const value = signature.slice(start, offset + length);
            if (value.length > 32 || !value.length) throw new Error('Invalid ECDSA component');
            return Buffer.concat([Buffer.alloc(32 - value.length), value]);
        };
        signature = Buffer.concat([component(4, rLength), component(sOffset + 2, signature[sOffset + 1])]);
    }
    return input + '.' + base64url(signature);
}
// Fixed provider endpoints: neither API input nor credentials can redirect secrets to another host.
function post(host: string, path: string, body: string, headers: OutgoingHttpHeaders): Promise<{ status: number; body: any }> {
    return new Promise(resolve => {
        const request = https.request({ hostname: host, path, method: 'POST', headers }, response => {
            let text = '';
            response.on('data', chunk => { text += chunk; if (text.length > 65536) request.destroy(); });
            response.on('end', () => {
                let data: any = {}; try { data = JSON.parse(text); } catch (_) { }
                resolve({ status: response.statusCode || 0, body: data });
            });
        });
        request.setTimeout(8000, () => request.destroy());
        request.on('error', () => resolve({ status: 0, body: {} }));
        request.end(body);
    });
}
@Injectable()
export class PushProvider {
    private appleTokens: { [environment: string]: { token: string; until: number } } = {};
    private googleToken = ''; private googleUntil = 0;
    async send(target: PushTarget, message: PushMessage): Promise<DeliveryResult> {
        if (process.env.PUSH_ENABLED !== 'true') return 'unconfigured';
        try { return target.platform === 'ios' ? await this.apple(target, message) : await this.google(target, message); }
        catch (_) { return 'retry'; } // Never log credentials, device tokens or provider response bodies.
    }
    private async apple(target: PushTarget, message: PushMessage): Promise<DeliveryResult> {
        const sandbox = target.environment === 'sandbox';
        const prefix = sandbox ? 'APNS_SANDBOX' : 'APNS_PRODUCTION';
        const path = process.env[prefix + '_KEY_PATH'], keyId = process.env[prefix + '_KEY_ID'];
        const team = process.env.APNS_TEAM_ID;
        if (!path || !keyId || !team) return 'unconfigured';
        const now = Date.now(), cached = this.appleTokens[target.environment];
        if (!cached || cached.until <= now) {
            this.appleTokens[target.environment] = {
                token: signedJwt({ alg: 'ES256', kid: keyId }, { iss: team, iat: Math.floor(now / 1000) }, readFileSync(path, 'utf8'), 'SHA256'),
                until: now + 20 * 60000,
            };
        }
        return new Promise(resolve => {
            const client = http2.connect(sandbox ? 'https://api.sandbox.push.apple.com' : 'https://api.push.apple.com');
            let done = false;
            const finish = (result: DeliveryResult) => { if (done) return; done = true; clearTimeout(timer); client.destroy(); resolve(result); };
            const timer = setTimeout(() => finish('retry'), 8000);
            client.on('error', () => finish('retry'));
            const request = client.request({
                ':method': 'POST', ':path': '/3/device/' + target.token,
                authorization: 'bearer ' + this.appleTokens[target.environment].token,
                'apns-topic': 'com.retention.memotopia', 'apns-push-type': 'alert', 'apns-priority': '10',
                'apns-expiration': String(Math.floor(message.expiresAt / 1000)), 'apns-collapse-id': 'challenge-' + message.id,
            });
            let status = 0, text = '';
            request.on('response', headers => { status = Number(headers[':status']); });
            request.on('data', chunk => { text += chunk; if (text.length > 65536) finish('retry'); });
            request.on('error', () => finish('retry'));
            request.on('end', () => {
                let reason = ''; try { reason = JSON.parse(text).reason; } catch (_) { }
                // BadDeviceToken can mean a mismatched signing environment: do not erase that token.
                finish(status === 200 ? 'sent' : status === 410 && reason === 'Unregistered' ? 'invalid' : 'retry');
            });
            request.end(JSON.stringify({ aps: { alert: { title: 'Memotopia', body: pushBody(message.kind) }, sound: 'default' }, route: 'challenges' }));
        });
    }
    private async google(target: PushTarget, message: PushMessage): Promise<DeliveryResult> {
        const path = process.env.FCM_CREDENTIALS_PATH;
        if (!path) return 'unconfigured';
        const credentials = JSON.parse(readFileSync(path, 'utf8'));
        if (!/^[a-z][a-z0-9-]{4,62}$/.test(credentials.project_id || '') || !credentials.client_email || !credentials.private_key) return 'unconfigured';
        if (this.googleUntil <= Date.now()) {
            const now = Math.floor(Date.now() / 1000);
            const assertion = signedJwt({ alg: 'RS256', typ: 'JWT' }, {
                iss: credentials.client_email, scope: 'https://www.googleapis.com/auth/firebase.messaging',
                aud: 'https://oauth2.googleapis.com/token', iat: now, exp: now + 3600,
            }, credentials.private_key, 'RSA-SHA256');
            const auth = await post('oauth2.googleapis.com', '/token', 'grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Ajwt-bearer&assertion=' + assertion,
                { 'Content-Type': 'application/x-www-form-urlencoded' });
            if (auth.status !== 200 || !auth.body.access_token) return 'retry';
            this.googleToken = auth.body.access_token; this.googleUntil = Date.now() + Math.min(3300, Number(auth.body.expires_in) || 300) * 1000;
        }
        // Data-only delivery lets the native service discard notifications after logout/account changes.
        const result = await post('fcm.googleapis.com', '/v1/projects/' + credentials.project_id + '/messages:send', JSON.stringify({ message: {
            token: target.token, data: { route: 'challenges', title: 'Memotopia', body: pushBody(message.kind), binding: String(target.revision), event: message.id },
            android: { priority: 'HIGH', ttl: Math.max(0, Math.floor((message.expiresAt - Date.now()) / 1000)) + 's' },
        } }), { Authorization: 'Bearer ' + this.googleToken, 'Content-Type': 'application/json' });
        const details = result.body.error && result.body.error.details || [];
        const invalid = details.some((detail: any) => detail['@type'] === 'type.googleapis.com/google.firebase.fcm.v1.FcmError' && detail.errorCode === 'UNREGISTERED');
        if (result.status === 401) this.googleUntil = 0;
        return result.status === 200 ? 'sent' : invalid ? 'invalid' : 'retry';
    }
}
