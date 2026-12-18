import { BadRequestException, ConflictException, NotFoundException } from '@nestjs/common';
import { gamesFor } from './sprint-rules';

// Ephemeral in-memory live room. Never persisted, never logged (GDPR).
export const PRESENT_MS = 8000;
export const IDLE_MS = 120000;
export const LEFT_MS = 20000;
export const MAX_MESSAGES = 30;
export const MAX_ROOMS = 5000;
export const PHRASE_MAX = 13;
export const EMOJI_MAX = 17;

interface Message { id: number; from: number; kind: 'phrase' | 'emoji'; code: number; at: number }
interface Proposal { from: number; game: string; state: 'pending' | 'accepted' | 'declined'; at: number }
interface Room {
    a: number; b: number;
    seen: { [user: number]: number };
    lastSay: { [user: number]: number };
    messages: Message[];
    nextId: number;
    proposal: Proposal | null;
    leftBy: number;
    leftAt: number;
}

export class LiveRoomStore {
    private rooms = new Map<string, Room>();
    constructor(private now: () => number = Date.now) {}

    size(): number { this.sweep(); return this.rooms.size; }

    private key(x: number, y: number): string { return Math.min(x, y) + ':' + Math.max(x, y); }

    private sweep(): void {
        const t = this.now();
        this.rooms.forEach((r, k) => {
            const last = Math.max(r.seen[r.a] || 0, r.seen[r.b] || 0);
            if (t - last > IDLE_MS || (r.leftBy && t - r.leftAt > LEFT_MS)) this.rooms.delete(k);
        });
    }

    private find(me: number, other: number): Room {
        this.sweep();
        const r = this.rooms.get(this.key(me, other));
        if (!r) throw new NotFoundException();
        return r;
    }

    enter(me: number, other: number) {
        if (!Number.isInteger(me) || !Number.isInteger(other) || me <= 0 || other <= 0 || me === other) throw new BadRequestException();
        this.sweep();
        const k = this.key(me, other);
        let r = this.rooms.get(k);
        if (r && r.leftBy) {
            // The one who left comes straight back while the friend is still in the room: same room again, nothing to tell.
            const other_ = r.a === me ? r.b : r.a;
            const o = r.seen[other_];
            if (r.leftBy === me && o !== undefined && this.now() - o <= PRESENT_MS) {
                r.leftBy = 0; r.leftAt = 0;
                // The game that was accepted before has been played (or abandoned): it must never start again just because someone steps back in.
                if (r.proposal && r.proposal.state === 'accepted') r.proposal = null;
            }
            else { this.rooms.delete(k); r = undefined; }
        }
        if (!r) {
            if (this.rooms.size >= MAX_ROOMS) throw new ConflictException();
            r = { a: Math.min(me, other), b: Math.max(me, other), seen: {}, lastSay: {}, messages: [], nextId: 1, proposal: null, leftBy: 0, leftAt: 0 };
            this.rooms.set(k, r);
        }
        r.seen[me] = this.now();
        return this.viewOf(r, me);
    }

    waiting(me: number): { rooms: { otherId: number }[] } {
        this.sweep();
        const t = this.now();
        const rooms: { otherId: number }[] = [];
        this.rooms.forEach(r => {
            if (r.a !== me && r.b !== me) return;
            const other = r.a === me ? r.b : r.a;
            if (r.leftBy) return;
            const o = r.seen[other];
            const m = r.seen[me];
            if (o !== undefined && t - o <= PRESENT_MS && (m === undefined || t - m > PRESENT_MS)) rooms.push({ otherId: other });
        });
        return { rooms };
    }

    view(me: number, other: number) {
        const r = this.find(me, other);
        r.seen[me] = this.now();
        return this.viewOf(r, me);
    }

    say(me: number, other: number, kind: any, code: any) {
        const r = this.find(me, other);
        if (r.leftBy) throw new ConflictException();
        if ((kind !== 'phrase' && kind !== 'emoji') || !Number.isInteger(code) || code < 0 || code > (kind === 'phrase' ? PHRASE_MAX : EMOJI_MAX)) throw new BadRequestException();
        const t = this.now();
        r.seen[me] = t;
        if (r.lastSay[me] !== undefined && t - r.lastSay[me] < 1000) throw new ConflictException();
        r.lastSay[me] = t;
        r.messages.push({ id: r.nextId++, from: me, kind, code, at: t });
        if (r.messages.length > MAX_MESSAGES) r.messages.splice(0, r.messages.length - MAX_MESSAGES);
        return this.viewOf(r, me);
    }

    propose(me: number, other: number, game: any) {
        const r = this.find(me, other);
        if (r.leftBy) throw new ConflictException();
        if (typeof game !== 'string' || gamesFor({ says: false }).indexOf(game) < 0) throw new BadRequestException();
        if (r.proposal && r.proposal.state === 'pending') throw new ConflictException();
        const t = this.now();
        r.seen[me] = t;
        r.proposal = { from: me, game, state: 'pending', at: t };
        return this.viewOf(r, me);
    }

    respond(me: number, other: number, accept: any) {
        const r = this.find(me, other);
        if (r.leftBy) throw new ConflictException();
        if (typeof accept !== 'boolean') throw new BadRequestException();
        if (!r.proposal || r.proposal.state !== 'pending' || r.proposal.from === me) throw new ConflictException();
        r.seen[me] = this.now();
        r.proposal.state = accept ? 'accepted' : 'declined';
        return this.viewOf(r, me);
    }

    leave(me: number, other: number) {
        const r = this.find(me, other);
        const t = this.now();
        r.seen[me] = t;
        if (!r.leftBy) { r.leftBy = me; r.leftAt = t; }
        return this.viewOf(r, me);
    }

    private viewOf(r: Room, me: number) {
        const other = r.a === me ? r.b : r.a;
        const t = this.now();
        return {
            serverTime: t,
            me,
            otherId: other,
            otherPresent: r.seen[other] !== undefined && t - r.seen[other] <= PRESENT_MS,
            messages: r.messages.map(m => ({ ...m })),
            proposal: r.proposal ? { from: r.proposal.from, game: r.proposal.game, state: r.proposal.state } : null,
            leftBy: r.leftBy,
        };
    }
}
