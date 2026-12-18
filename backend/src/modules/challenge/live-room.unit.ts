import { LiveRoomStore } from './live-room.store';

describe('LiveRoomStore', () => {
    let t: number;
    let s: LiveRoomStore;
    beforeEach(() => { t = 1000000; s = new LiveRoomStore(() => t); });

    it('whitelists phrase and emoji codes', () => {
        s.enter(1, 2);
        expect(() => s.say(1, 2, 'phrase', 13)).not.toThrow();
        t += 1000;
        expect(() => s.say(1, 2, 'phrase', 14)).toThrow();
        expect(() => s.say(1, 2, 'phrase', -1)).toThrow();
        expect(() => s.say(1, 2, 'emoji', 18)).toThrow();
        expect(() => s.say(1, 2, 'emoji', 17)).not.toThrow();
        expect(() => s.say(1, 2, 'text', 1)).toThrow();
        t += 1000;
        expect(() => s.say(1, 2, 'phrase', 1.5)).toThrow();
    });

    it('rate limits to one message per second per user', () => {
        s.enter(1, 2); s.enter(2, 1);
        s.say(1, 2, 'phrase', 0);
        t += 500;
        expect(() => s.say(1, 2, 'phrase', 1)).toThrow();
        expect(() => s.say(2, 1, 'phrase', 1)).not.toThrow();
        t += 500;
        expect(() => s.say(1, 2, 'phrase', 1)).not.toThrow();
    });

    it('keeps only the last 30 messages with incrementing ids', () => {
        s.enter(1, 2);
        for (let i = 0; i < 40; i++) { s.say(1, 2, 'emoji', i % 10); t += 1000; }
        const v = s.view(1, 2);
        expect(v.messages.length).toBe(30);
        expect(v.messages[0].id).toBe(11);
        expect(v.messages[29].id).toBe(40);
        expect(v.messages[29].from).toBe(1);
    });

    it('presence times out after 8 s', () => {
        s.enter(1, 2);
        expect(s.view(1, 2).otherPresent).toBe(false);
        s.view(2, 1);
        expect(s.view(1, 2).otherPresent).toBe(true);
        t += 8000;
        expect(s.view(1, 2).otherPresent).toBe(true);
        t += 1;
        expect(s.view(1, 2).otherPresent).toBe(false);
    });

    it('propose and respond rules', () => {
        s.enter(1, 2); s.enter(2, 1);
        expect(() => s.propose(1, 2, 'Nope')).toThrow();
        expect(() => s.propose(1, 2, 'Says')).toThrow();
        s.propose(1, 2, 'Pairs');
        expect(s.view(2, 1).proposal).toEqual({ from: 1, game: 'Pairs', state: 'pending' });
        expect(() => s.propose(2, 1, 'Boxes')).toThrow();
        expect(() => s.respond(1, 2, true)).toThrow();
        expect(s.respond(2, 1, false).proposal.state).toBe('declined');
        expect(() => s.respond(2, 1, true)).toThrow();
        s.propose(2, 1, 'Boxes');
        expect(s.respond(1, 2, true).proposal).toEqual({ from: 2, game: 'Boxes', state: 'accepted' });
        s.propose(1, 2, 'Flash');
        expect(s.view(2, 1).proposal.state).toBe('pending');
    });

    it('leave semantics and deletion after 20 s', () => {
        s.enter(1, 2); s.enter(2, 1);
        const v = s.leave(1, 2);
        expect(v.leftBy).toBe(1);
        expect(s.view(2, 1).leftBy).toBe(1);
        t += 1000;
        expect(() => s.say(2, 1, 'phrase', 0)).toThrow();
        expect(() => s.propose(2, 1, 'Pairs')).toThrow();
        t += 19000;
        s.view(2, 1);
        t += 1;
        expect(() => s.view(2, 1)).toThrow();
        expect(s.size()).toBe(0);
    });

    it('re-entering a left room makes a fresh one', () => {
        s.enter(1, 2); s.say(1, 2, 'phrase', 0); s.leave(1, 2);
        const v = s.enter(2, 1);
        expect(v.leftBy).toBe(0);
        expect(v.messages.length).toBe(0);
    });

    it('the leaver coming back while the friend is still there reopens the same room', () => {
        s.enter(1, 2); s.enter(2, 1); s.say(1, 2, 'phrase', 0); s.leave(1, 2);
        t += 2000;
        s.view(2, 1);
        const v = s.enter(1, 2);
        expect(v.leftBy).toBe(0);
        expect(v.messages.length).toBe(1);
        expect(s.view(2, 1).leftBy).toBe(0);
    });

    it('an accepted game does not come back when the leaver steps in again (no restart loop)', () => {
        s.enter(1, 2); s.enter(2, 1); s.propose(1, 2, 'Pairs'); s.respond(2, 1, true); s.leave(1, 2);
        t += 2000;
        s.view(2, 1);
        const v = s.enter(1, 2);
        expect(v.proposal).toBeNull();
        expect(s.view(2, 1).proposal).toBeNull();
    });

    it('sweeps idle rooms after 120 s and 404s', () => {
        s.enter(1, 2); s.enter(3, 4);
        t += 119000;
        s.view(3, 4);
        t += 2000;
        expect(() => s.view(1, 2)).toThrow();
        expect(s.view(3, 4).me).toBe(3);
        expect(s.size()).toBe(1);
    });

    it('lists rooms where the other is waiting', () => {
        s.enter(2, 1);
        expect(s.waiting(1)).toEqual({ rooms: [{ otherId: 2 }] });
        expect(s.waiting(2)).toEqual({ rooms: [] });
        s.view(1, 2);
        expect(s.waiting(1)).toEqual({ rooms: [] });
        t += 9000;
        expect(s.waiting(1)).toEqual({ rooms: [] });
        s.view(2, 1);
        expect(s.waiting(1)).toEqual({ rooms: [{ otherId: 2 }] });
        s.leave(2, 1);
        expect(s.waiting(1)).toEqual({ rooms: [] });
    });

    it('caps total rooms', () => {
        for (let i = 0; i < 5000; i++) s.enter(1, i + 2);
        expect(() => s.enter(7, 99999)).toThrow();
    });
});
