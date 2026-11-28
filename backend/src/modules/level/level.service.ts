import {
    BadRequestException,
    ForbiddenException,
    Injectable,
    NotFoundException,
} from '@nestjs/common';

import { GameLevel } from '~common/db/entities/game-level.entity';
import { Game } from '~common/db/entities/game.entity';
import { UserStatistics } from '~common/db/entities/user-statistics.entity';
import { User } from '~common/db/entities/user.entity';
import { UserStatisticsService } from '~modules/user-statistics/user-statistics.service';
import { UserService } from '~modules/user/user.service';

import { LevelReqDto } from './dto/level-req.dto';
import { LevelResDto } from './dto/level-res.dto';
import { StarsAvgDto } from './dto/stars-avg.dto';
import { UpdateLevelReqDto } from './dto/update-level-req.dto';
import { GameRepository } from './game.repository';
import { LevelRepository } from './level.repository';
import { EntityManager } from 'typeorm';
import { bestResult, isValidResult, xpForImprovement, levelFromXp } from './level-rules';

@Injectable()
export class LevelService {
    constructor(
        private levelRepository: LevelRepository,
        private gameRepository: GameRepository,
        private userStatisticsService: UserStatisticsService,
        private userService: UserService,
    ) {}

    async create(levelReqDto: LevelReqDto, user: User): Promise<User> {
        const { score, level, stars, gameName } = levelReqDto;
        if (!isValidResult(level, stars, score)) throw new BadRequestException('Invalid level result');
        return this.saveResult(user, stars, score, async manager => {
            const game = await manager.findOne(Game, { gameName });
            if (!game) throw new NotFoundException(`Game with name "${gameName}" not found!`);
            const existing = await manager.findOne(GameLevel, { where: { user, game, level } });
            return existing || manager.create(GameLevel, { user, game, level, stars: 0, score: 0 });
        });
    }

    /** Serialize level receipts and Athlete rewards on the same account row.
     * The result and its XP commit together: retries cannot duplicate or lose a reward.
     */
    private async saveResult(user: User, stars: number, score: number,
        resolve: (manager: EntityManager) => Promise<GameLevel>): Promise<User> {
        await this.levelRepository.manager.transaction(async manager => {
            const statistics = await manager.findOne(UserStatistics, {
                where: { user }, lock: { mode: 'pessimistic_write' },
            });
            if (!statistics) throw new NotFoundException(`Statistics with id ${user.id} not found`);
            const result = await resolve(manager);
            if (!isValidResult(result.level, stars, score)) throw new BadRequestException('Invalid level result');
            const previousStars = result.stars;
            const best = bestResult(result, { stars, score });
            if (!result.id || best.stars !== result.stars || best.score !== result.score) {
                result.stars = best.stars; result.score = best.score;
                await manager.save(GameLevel, result);
            }
            const xp = xpForImprovement(result.level, previousStars, best.stars);
            if (xp > 0) {
                await manager.increment(UserStatistics, { id: statistics.id }, 'xp', xp);
                await manager.update(UserStatistics, statistics.id, {
                    level: levelFromXp(statistics.xp + xp, statistics.level),
                });
            }
        });
        return this.userService.getUserEntityById(user.id);
    }

    async findAll(gameName: string, user: User): Promise<LevelResDto[]> {
        const game = await this.gameRepository.findOne({ gameName });

        if (!game) throw new NotFoundException(`Game with name "${gameName}" not found!`);

        return await this.levelRepository.find({ where: { user, game }, order: { level: 'ASC' } });
    }

    async update(id: string, user: User, updateLevel: UpdateLevelReqDto): Promise<User> {
        return this.saveResult(user, updateLevel.stars, updateLevel.score, async manager => {
            const result = await manager.findOne(GameLevel, id, { relations: ['user'] });
            if (!result) throw new NotFoundException(`Level with id "${id}" not found!`);
            if (result.user.id !== user.id) throw new ForbiddenException('You are not allowed to update this level.');
            return result;
        });
    }

    async getStarsAvg(user: User): Promise<StarsAvgDto> {
        const levels: GameLevel[] =  await this.levelRepository.find({user});
        let returnValue = 0;
        let sum = 0;

        if (levels.length > 0) {
            for (const level of levels) {
                sum += level.stars;
            }

            returnValue = sum/levels.length;
        }

        return {'avg': Math.round(returnValue * 100) / 100};
    }
}
