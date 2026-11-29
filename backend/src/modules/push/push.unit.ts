import { createVerify, generateKeyPairSync } from 'crypto';
import { PushProvider, pushBody, signedJwt } from './push-provider';
import { PushRegistration, PushService, hashPushValue, validatePushBinding } from './push.service';

function registration(revision = 1): PushRegistration {
    return { installation: '00000000-0000-4000-8000-000000000001', proof: 'a'.repeat(64), revision,
        token: 'b'.repeat(64), platform: 'ios', environment: 'sandbox', foreground: true };
}
describe('Push privacy and binding validation', () => {
    test('accepts provider token formats without treating them as URLs', () => {
        validatePushBinding(registration());
        validatePushBinding({ ...registration(), platform: 'android', environment: 'production', token: 'example:token_for_fcm_1234567' });
    });
    test.each([
        { token: 'https://example.invalid/secret' }, { platform: 'web' }, { environment: 'localhost' },
        { revision: 0 }, { revision: 1.5 }, { revision: Number.MAX_SAFE_INTEGER + 1 },
        { proof: 'not-a-proof' }, { installation: 'not-a-uuid' }, { foreground: 'yes' },
    ])('rejects malformed registration %p', value => {
        expect(() => validatePushBinding({ ...registration(), ...value } as PushRegistration)).toThrow();
    });
    test('does not accept Android sandbox or an oversized token', () => {
        expect(() => validatePushBinding({ ...registration(), platform: 'android' })).toThrow();
        expect(() => validatePushBinding({ ...registration(), token: 'b'.repeat(4097) })).toThrow();
    });
    test('revocation requires the installation secret even without a login JWT', () => {
        validatePushBinding(registration(), true);
        expect(() => validatePushBinding({ ...registration(), proof: '' }, true)).toThrow();
    });
    test('notification bodies do not include player, game, score, or credential data', () => {
        for (const kind of ['invitation','accepted','declined','turn','result']) {
            expect(pushBody(kind)).toMatch(/challenge/i);
            expect(pushBody(kind)).not.toMatch(/\{|token|score|@/i);
        }
    });
});
describe('Provider authentication', () => {
    test('ES256 emits verifiable JOSE signatures including DER padding cases', () => {
        const pair = generateKeyPairSync('ec', { namedCurve: 'prime256v1' });
        const privateKey = pair.privateKey.export({ format: 'pem', type: 'pkcs8' }).toString();
        for (let i = 0; i < 64; i++) {
            const jwt = signedJwt({ alg: 'ES256', kid: 'test-only' }, { iss: 'test-team', iat: i }, privateKey, 'SHA256');
            const parts = jwt.split('.'), verifier = createVerify('SHA256');
            const signature = Buffer.from(parts[2].replace(/-/g,'+').replace(/_/g,'/'), 'base64');
            expect(signature.length).toBe(64);
            verifier.update(parts[0] + '.' + parts[1]); verifier.end();
            expect(verifier.verify({ key: pair.publicKey, dsaEncoding: 'ieee-p1363' } as any, signature)).toBe(true);
        }
    });
    test('RS256 service-account assertion verifies without adding an SDK or changing Node', () => {
        const pair = generateKeyPairSync('rsa', { modulusLength: 2048 });
        const jwt = signedJwt({ alg: 'RS256' }, { aud: 'https://oauth2.googleapis.com/token', exp: 100 }, pair.privateKey.export({format:'pem',type:'pkcs8'}).toString(), 'RSA-SHA256');
        const parts = jwt.split('.'), verifier = createVerify('RSA-SHA256');
        verifier.update(parts[0] + '.' + parts[1]); verifier.end();
        expect(verifier.verify(pair.publicKey, Buffer.from(parts[2].replace(/-/g,'+').replace(/_/g,'/'),'base64'))).toBe(true);
    });
    test('disabled provider performs no network request', async () => {
        const previous = process.env.PUSH_ENABLED; delete process.env.PUSH_ENABLED;
        try { expect(await new PushProvider().send({platform:'ios',environment:'sandbox',token:'fake',revision:'1'},{id:'1',kind:'invitation',expiresAt:Date.now()+1000})).toBe('unconfigured'); }
        finally { if (previous === undefined) delete process.env.PUSH_ENABLED; else process.env.PUSH_ENABLED = previous; }
    });
});
describe('Account change and stale request handling', () => {
    function service(row: any) {
        const manager = { query: jest.fn(async (sql: string) => sql.startsWith('SELECT *') ? [row] : []) };
        const connection = { transaction: async (fn: any) => fn(manager), query: jest.fn(async () => []) };
        return { value: new PushService(connection as any, new PushProvider()), manager, connection };
    }
    test('a late registration cannot restore a logged-out binding', async () => {
        const setup = service({proofHash:hashPushValue('a'.repeat(64)),revision:3,userId:null});
        expect(await setup.value.register(10,registration(2))).toEqual({registered:false});
        expect(setup.manager.query.mock.calls.some(call => call[0].startsWith('INSERT'))).toBe(false);
    });
    test('an equal revision cannot reassign a device to a different account', async () => {
        const setup = service({proofHash:hashPushValue('a'.repeat(64)),revision:3,userId:11});
        expect(await setup.value.register(10,registration(3))).toEqual({registered:false});
    });
    test('another installation proof cannot change an existing registration', async () => {
        const setup = service({proofHash:hashPushValue('c'.repeat(64)),revision:1,userId:10});
        await expect(setup.value.register(10,registration(2))).rejects.toThrow();
    });
    test('database errors cannot leak token parameters to error reporting', async () => {
        const connection = { transaction: async () => { throw Object.assign(new Error('synthetic database failure'), { parameters: ['private-token'] }); } };
        const value = new PushService(connection as any,new PushProvider());
        for (const request of [() => value.register(10,registration()), () => value.unregister(registration())]) {
            let failure: any; try { await request(); } catch (error) { failure = error; }
            expect(failure).toBeDefined(); expect(failure.parameters).toBeUndefined();
            expect(JSON.stringify(failure)).not.toContain('private-token');
        }
    });
});
