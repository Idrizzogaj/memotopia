import { Body, Controller, Post, Req, UseGuards } from '@nestjs/common';
import { Request } from 'express';
import { JwtAuthGuard } from '~common/guards/jwt.guard';
import { GetUser } from '~common/decorators/user.decorator';
import { User } from '~common/db/entities/user.entity';
import { rateLimit } from '~common/rate-limit';
import { PushRegistration, PushService } from './push.service';

@Controller('push')
export class PushController {
    constructor(private service: PushService) {}
    @Post('prepare') @UseGuards(JwtAuthGuard)
    prepare(@GetUser() user: User, @Body() body: PushRegistration) {
        rateLimit('push-prepare:' + user.id, 30, 60000);
        return this.service.prepare(body);
    }
    @Post('register') @UseGuards(JwtAuthGuard)
    register(@GetUser() user: User, @Body() body: PushRegistration) {
        rateLimit('push-register:' + user.id, 120, 60000);
        return this.service.register(user.id, body);
    }
    @Post('unregister')
    unregister(@Body() body: PushRegistration, @Req() request: Request) {
        rateLimit('push-revoke:' + request.ip, 60, 60000);
        return this.service.unregister(body);
    }
}
