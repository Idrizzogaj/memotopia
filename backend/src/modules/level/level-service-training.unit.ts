import { BadRequestException, ForbiddenException } from '@nestjs/common';
import { Game } from '~common/db/entities/game.entity';
import { GameLevel } from '~common/db/entities/game-level.entity';
import { UserStatistics } from '~common/db/entities/user-statistics.entity';
import { LevelService } from './level.service';

// This unit boundary does not exercise login/JWT. The real production-runtime imports
// are exercised separately in the disposable PostgreSQL integration environment.
jest.mock('~modules/user/user.service', () => ({ UserService: class {} }));

describe('transactional level receipts', () => {
    const user: any = { id: 42 };
    let service: LevelService, manager: any, rows: any[], statistics: any, response: jest.Mock;
    beforeEach(() => {
        rows = [];
        statistics = { id: 8, xp: 75, level: 1, timePlayed: 123, numberOfWinChallenges: 4 };
        manager = {
            findOne: jest.fn(async (entity, condition) => {
                if (entity === UserStatistics) return { ...statistics };
                if (entity === Game) return { id: 4, gameName: condition.gameName };
                if (entity === GameLevel) {
                    const found = typeof condition === 'string' ? rows.find(r => r.id === Number(condition))
                        : rows.find(r => r.level === condition.where.level && r.game.gameName === condition.where.game.gameName);
                    return found ? { ...found } : undefined;
                }
            }),
            create: jest.fn((entity, value) => Object.assign(new entity(), value)),
            save: jest.fn(async (_entity, value) => {
                if (!value.id) value.id = rows.length + 1;
                const old = rows.findIndex(r => r.id === value.id);
                if (old < 0) rows.push({ ...value }); else rows[old] = { ...value };
                return value;
            }),
            increment: jest.fn(async (_entity, _where, field, delta) => { statistics[field] += delta; }),
            update: jest.fn(async (_entity, _id, values) => { Object.assign(statistics, values); }),
        };
        manager.transaction = jest.fn(async fn => fn(manager));
        response = jest.fn(async () => ({ id: user.id, userStatistics: { ...statistics } }));
        service = new LevelService({ manager } as any, {} as any, {} as any, { getUserEntityById: response } as any);
    });
    it.each(['Pairs', 'Boxes', 'Flash', 'FlashingPairs', 'Sort'])(
        '%s pays only improved stars/first-clear bonuses while preserving other statistics', async gameName => {
            await service.create({ gameName, level: 1, stars: 1, score: 5 }, user);
            expect(statistics.xp).toBe(86);
            await service.create({ gameName, level: 1, stars: 1, score: 7 }, user);
            expect(statistics.xp).toBe(86);
            await service.create({ gameName, level: 1, stars: 3, score: 10 }, user);
            expect(statistics.xp).toBe(106); expect(statistics.level).toBe(2);
            await service.update('1', user, { stars: 1, score: 2 });
            expect(rows).toHaveLength(1); expect(rows[0].stars).toBe(3); expect(rows[0].score).toBe(10);
            expect(statistics.xp).toBe(106); expect(statistics.timePlayed).toBe(123); expect(statistics.numberOfWinChallenges).toBe(4);
            expect(manager.findOne).toHaveBeenCalledWith(UserStatistics, { where: { user }, lock: { mode: 'pessimistic_write' } });
        },
    );
    it('credits the level20bonus once and leaves the receipt inside the same transaction', async () => {
        await service.create({ gameName: 'Sort', level: 20, stars: 1, score: 25 }, user);
        expect(statistics.xp).toBe(305);
        await service.create({ gameName: 'Sort', level: 20, stars: 3, score: 25 }, user);
        expect(statistics.xp).toBe(325); expect(rows).toHaveLength(1);
        expect(manager.transaction).toHaveBeenCalledTimes(2);
    });
    it('rejects invalid results without writing a receipt or XP', async () => {
        await expect(service.create({ gameName: 'Sort', level: 21, stars: 3, score: 25 }, user)).rejects.toBeInstanceOf(BadRequestException);
        expect(manager.save).not.toHaveBeenCalled(); expect(manager.increment).not.toHaveBeenCalled();
    });
    it('forbids changing another account result', async () => {
        rows.push({ id: 1, user: { id: 99 }, level: 1, stars: 3, score: 20, game: { gameName: 'Sort' } });
        await expect(service.update('1', user, { stars: 3, score: 25 })).rejects.toBeInstanceOf(ForbiddenException);
        expect(manager.save).not.toHaveBeenCalled(); expect(manager.increment).not.toHaveBeenCalled();
    });
    it('propagates a reward failure instead of reporting successful progress', async () => {
        manager.increment.mockRejectedValue(new Error('synthetic reward failure'));
        await expect(service.create({ gameName: 'Sort', level: 1, stars: 3, score: 5 }, user)).rejects.toThrow('synthetic reward failure');
        expect(response).not.toHaveBeenCalled();
        // Real PostgreSQL rollback/concurrency is covered by check-training-memory.cjs, not this mock.
    });
});
