import { MigrationInterface, QueryRunner } from 'typeorm';

/** Chain and Says pay XP and store their level stars like Pairs, Boxes and Flash, so they need rows in the game catalogue. */
export class AddChainSaysGames1796000000000 implements MigrationInterface {
    name = 'AddChainSaysGames1796000000000';
    async up(queryRunner: QueryRunner): Promise<void> {
        await queryRunner.query(
            'INSERT INTO "game" ("gameName") VALUES ($1), ($2) ON CONFLICT ("gameName") DO NOTHING',
            ['Chain', 'Says'],
        );
    }
    async down(_queryRunner: QueryRunner): Promise<void> {
        // Keep catalogue rows and earned results when rolling back application code.
    }
}
