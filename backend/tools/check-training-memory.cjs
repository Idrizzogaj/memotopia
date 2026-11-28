/* Run only in the disposable internal-network PostgreSQL test environment. */
require('reflect-metadata');
require('tsconfig-paths').register({ baseUrl: '/app/dist/src', paths: { '~*': ['*'] } });
const assert = require('assert');
const { createConnection } = require('typeorm');
const base = '/app/dist/src/';
const { Game } = require(base + 'common/db/entities/game.entity');
const { GameLevel } = require(base + 'common/db/entities/game-level.entity');
const { User } = require(base + 'common/db/entities/user.entity');
const { UserStatistics } = require(base + 'common/db/entities/user-statistics.entity');
const { Achievement } = require(base + 'common/db/entities/achievement.entity');
const { LevelRepository } = require(base + 'modules/level/level.repository');
const { GameRepository } = require(base + 'modules/level/game.repository');
const { AchievementRepository } = require(base + 'modules/achievements/achievements.repository');
const { LevelService } = require(base + 'modules/level/level.service');
const { AchievementsService } = require(base + 'modules/achievements/achievements.service');
const { AddTrainingMemoryGames1795900000000 } = require(base + 'common/db/migrations/1795900000000-AddTrainingMemoryGames');
const { achievementConstants } = require(base + 'modules/achievements/achievements.constants');

async function run() {
    assert.strictEqual(process.env.TRAINING_TEST_ONLY, '1', 'Disposable test environment required');
    assert.strictEqual(process.env.TRAINING_TEST_DB_HOST, 'training-postgres', 'Refuse any production database');
    const db = await createConnection({ type: 'postgres', host: 'training-postgres', port: 5432,
        username: 'training_test', database: 'training_test', synchronize: true, migrationsRun: false,
        entities: [base + 'common/db/entities/*.entity.js'], logging: false });
    try {
        const manager = db.manager;
        for (const [id, gameName] of [[1, 'Flash'], [2, 'Pairs'], [3, 'Boxes']]) await manager.save(Game, { id, gameName });
        await manager.query(`SELECT setval(pg_get_serial_sequence('game','id'),3,true)`);
        const migration = new AddTrainingMemoryGames1795900000000();
        const runner = db.createQueryRunner(); await migration.up(runner); await migration.up(runner); await migration.down(runner); await runner.release();
        const catalogue = await manager.find(Game);
        assert.strictEqual(catalogue.length, 5);
        for (const [id, name] of [[1, 'Flash'], [2, 'Pairs'], [3, 'Boxes']]) assert(catalogue.some(g => g.id === id && g.gameName === name));
        for (const key of ['flashingpairs-first','flashingpairs-all','flashingpairs-star','athlete-one-heart-flashingpairs','sort-first','sort-all','sort-star','athlete-one-heart-sort']) assert(achievementConstants.includes(key));
        const owner = await manager.save(User, manager.create(User, { email: 'training-verification@example.invalid', username: 'training-verification', provider: 'email' }));
        await manager.save(UserStatistics, manager.create(UserStatistics, { user: owner, xp: 75, level: 1, timePlayed: 123, numberOfWinChallenges: 4 }));
        const levels = new LevelService(db.getCustomRepository(LevelRepository), db.getCustomRepository(GameRepository), {}, { getUserEntityById: id => manager.findOne(User, id) });
        const badges = new AchievementsService(db.getCustomRepository(AchievementRepository));
        let expected = 75;
        const statistics = () => manager.findOne(UserStatistics, { where: { user: owner } });
        for (const gameName of ['FlashingPairs', 'Sort']) {
            const athlete = 'athlete-one-heart-' + gameName.toLowerCase();
            await assert.rejects(() => badges.create({ achievements: [athlete] }, owner), /Complete level 20 first/);
            assert.strictEqual((await statistics()).xp, expected);
            const send = (level, stars = 3) => levels.create({ gameName, level, stars, score: 25 }, owner);
            await send(1, 1); expected += 11;
            await send(1, 1); assert.strictEqual((await statistics()).xp, expected);
            await send(1, 3); expected += 20;
            await Promise.all(Array.from({ length: 5 }, () => send(2))); expected += 32;
            const game = catalogue.find(g => g.gameName === gameName);
            assert.strictEqual(await manager.count(GameLevel, { where: { user: owner, game, level: 2 } }), 1, 'Concurrent retries must create exactly one receipt');
            await send(20); expected += 250;
            await Promise.all([...[3,4,5,6,7,8].map(n => send(n)), badges.create({ achievements: [athlete] }, owner), badges.create({ achievements: [athlete] }, owner)]);
            expected += [3,4,5,6,7,8].reduce((sum,n) => sum + 30 + n, 0) + 500;
            await Promise.all([send(9, 1), send(9, 3)]); expected += 39;
            await send(20); await badges.create({ achievements: [athlete] }, owner);
            assert.strictEqual((await statistics()).xp, expected, 'Level and Athlete rewards must not overwrite each other');
            assert.strictEqual(await manager.count(Achievement, { where: { user: owner, name: athlete } }), 1);
            assert.strictEqual((await manager.findOne(GameLevel, { where: { user: owner, game, level: 9 } })).stars, 3);
            await assert.rejects(() => send(21), /Invalid level result/);
        }
        const legacyXp = expected;
        await levels.create({ gameName: 'Pairs', level: 1, stars: 3, score: 10 }, owner); expected += 31;
        await levels.create({ gameName: 'Pairs', level: 1, stars: 3, score: 10 }, owner);
        assert.strictEqual((await statistics()).xp, legacyXp + 31);
        const stats = await statistics(); assert.strictEqual(stats.xp, expected); assert.strictEqual(stats.level, Math.floor(expected / 100) + 1);
        assert.strictEqual(stats.timePlayed, 123); assert.strictEqual(stats.numberOfWinChallenges, 4);

        // Force a database failure after the level insert, proving both writes roll back together.
        const failedOwner = await manager.save(User, manager.create(User, { email: 'rollback-verification@example.invalid', username: 'rollback-verification', provider: 'email' }));
        await manager.save(UserStatistics, manager.create(UserStatistics, { user: failedOwner, xp: 75, level: 1 }));
        assert(Number.isInteger(failedOwner.id));
        await manager.query(`CREATE FUNCTION training_fail_xp() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN IF NEW."userId"=${failedOwner.id} AND NEW.xp<>OLD.xp THEN RAISE EXCEPTION 'synthetic XP failure'; END IF; RETURN NEW; END $$`);
        await manager.query('CREATE TRIGGER training_fail_xp BEFORE UPDATE OF xp ON user_statistics FOR EACH ROW EXECUTE FUNCTION training_fail_xp()');
        await assert.rejects(() => levels.create({ gameName: 'Sort', level: 1, stars: 3, score: 5 }, failedOwner), /synthetic XP failure/);
        assert.strictEqual(await manager.count(GameLevel, { where: { user: failedOwner } }), 0);
        assert.strictEqual((await manager.findOne(UserStatistics, { where: { user: failedOwner } })).xp, 75);
        console.log('TRAINING_POSTGRES_INTEGRATION_PASSED: catalogue idempotency/legacy IDs, eight badges, improvement XP, concurrent retries, level/Athlete concurrency, one500XP receipt, retained counters, legacy Pairs, transactional failure rollback. Disposable database only.');
    } finally { await db.close(); }
}
run().catch(error => { console.error('TRAINING_POSTGRES_INTEGRATION_FAILED:', error.message); process.exitCode = 1; });
