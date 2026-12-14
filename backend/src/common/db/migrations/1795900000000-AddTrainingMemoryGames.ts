import { MigrationInterface, QueryRunner } from 'typeorm';

export class AddTrainingMemoryGames1795900000000 implements MigrationInterface {
    name = 'AddTrainingMemoryGames1795900000000';
    async up(queryRunner: QueryRunner): Promise<void> {
        await queryRunner.query(
            'INSERT INTO "game" ("gameName") VALUES ($1), ($2) ON CONFLICT ("gameName") DO NOTHING',
            ['FlashingPairs', 'Sort'],
        );
    }
    async down(_queryRunner: QueryRunner): Promise<void> {
        // Keep catalogue rows and earned results when rolling back application code.
    }
}
