import { ForbiddenException, Injectable } from '@nestjs/common';
import { InjectConnection } from '@nestjs/typeorm';
import { Connection } from 'typeorm';
import { LiveRoomStore } from './live-room.store';

@Injectable()
export class LiveRoomService {
    private store = new LiveRoomStore();
    constructor(@InjectConnection() private connection: Connection) {}

    async enter(me: number, other: number) {
        if (!Number.isInteger(other) || other <= 0 || other === me) throw new ForbiddenException();
        const lo = Math.min(me, other), hi = Math.max(me, other);
        const friend = await this.connection.query('SELECT 1 FROM player_friend WHERE accepted AND "lowId"=$1 AND "highId"=$2', [lo, hi]);
        if (!friend.length) throw new ForbiddenException();
        const blocked = await this.connection.query('SELECT 1 FROM player_block WHERE ("ownerId"=$1 AND "targetId"=$2) OR ("ownerId"=$2 AND "targetId"=$1)', [me, other]);
        if (blocked.length) throw new ForbiddenException();
        return this.store.enter(me, other);
    }
    waiting(me: number) { return this.store.waiting(me); }
    view(me: number, other: number) { return this.store.view(me, other); }
    say(me: number, other: number, body: any) { return this.store.say(me, other, body && body.kind, body && body.code); }
    propose(me: number, other: number, body: any) { return this.store.propose(me, other, body && body.game); }
    respond(me: number, other: number, body: any) { return this.store.respond(me, other, body && body.accept); }
    leave(me: number, other: number) { return this.store.leave(me, other); }
}
