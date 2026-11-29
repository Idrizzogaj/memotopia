import { MigrationInterface, QueryRunner } from 'typeorm';

export class AddChallengePush1795900001000 implements MigrationInterface {
    name = 'AddChallengePush1795900001000';
    async up(runner: QueryRunner): Promise<void> {
        await runner.query(`CREATE TABLE IF NOT EXISTS push_device (
            id uuid PRIMARY KEY, "proofHash" varchar(64) NOT NULL,
            revision bigint NOT NULL, "userId" integer REFERENCES "user"(id) ON DELETE CASCADE,
            platform varchar(8) NOT NULL, environment varchar(12) NOT NULL,
            token varchar(4096) NOT NULL, "tokenHash" varchar(64) NOT NULL,
            "foregroundUntil" bigint NOT NULL DEFAULT 0, "updatedAt" timestamptz NOT NULL DEFAULT now())`);
        await runner.query('CREATE INDEX IF NOT EXISTS "IDX_push_user" ON push_device ("userId")');
        await runner.query('CREATE UNIQUE INDEX IF NOT EXISTS "IDX_push_token" ON push_device ("tokenHash")');
        await runner.query(`CREATE TABLE IF NOT EXISTS push_job (
            id bigserial PRIMARY KEY, "eventKey" varchar(160) NOT NULL,
            "userId" integer NOT NULL REFERENCES "user"(id) ON DELETE CASCADE,
            "senderId" integer NOT NULL REFERENCES "user"(id) ON DELETE CASCADE,
            "deviceId" uuid NOT NULL REFERENCES push_device(id) ON DELETE CASCADE,
            revision bigint NOT NULL, kind varchar(24) NOT NULL, "battleId" integer NOT NULL,
            attempts integer NOT NULL DEFAULT 0, "nextAt" bigint NOT NULL,
            "expiresAt" bigint NOT NULL, "finishedAt" bigint,
            UNIQUE ("eventKey", "deviceId"))`);
        await runner.query('CREATE INDEX IF NOT EXISTS "IDX_push_pending" ON push_job ("nextAt") WHERE "finishedAt" IS NULL');
    }
    async down(_runner: QueryRunner): Promise<void> {
        // Retain registrations when rolling back application code. Never delete user data here.
    }
}
