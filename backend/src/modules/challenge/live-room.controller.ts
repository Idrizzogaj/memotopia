import { Body, Controller, Get, Param, ParseIntPipe, Post, UseGuards } from '@nestjs/common';
import { JwtAuthGuard } from '~common/guards/jwt.guard';
import { GetUser } from '~common/decorators/user.decorator';
import { User } from '~common/db/entities/user.entity';
import { LiveRoomService } from './live-room.service';

@Controller('live-room')
@UseGuards(JwtAuthGuard)
export class LiveRoomController {
    constructor(private service: LiveRoomService) {}
    @Get() waiting(@GetUser() user: User) { return this.service.waiting(user.id); }
    @Post(':friendId/enter') enter(@GetUser() user: User, @Param('friendId', ParseIntPipe) friendId: number) { return this.service.enter(user.id, friendId); }
    @Get(':friendId') view(@GetUser() user: User, @Param('friendId', ParseIntPipe) friendId: number) { return this.service.view(user.id, friendId); }
    @Post(':friendId/say') say(@GetUser() user: User, @Param('friendId', ParseIntPipe) friendId: number, @Body() body: { kind: string; code: number }) { return this.service.say(user.id, friendId, body); }
    @Post(':friendId/propose') propose(@GetUser() user: User, @Param('friendId', ParseIntPipe) friendId: number, @Body() body: { game: string }) { return this.service.propose(user.id, friendId, body); }
    @Post(':friendId/respond') respond(@GetUser() user: User, @Param('friendId', ParseIntPipe) friendId: number, @Body() body: { accept: boolean }) { return this.service.respond(user.id, friendId, body); }
    @Post(':friendId/leave') leave(@GetUser() user: User, @Param('friendId', ParseIntPipe) friendId: number) { return this.service.leave(user.id, friendId); }
}
