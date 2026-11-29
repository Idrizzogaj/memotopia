// Real PostgreSQL + production Node runtime, fake transport, disposable internal network only.
require('reflect-metadata');
require('tsconfig-paths').register({baseUrl:'/app/dist/src',paths:{'~*':['*']}});
const assert=require('assert');
const {createConnection}=require('typeorm');
const base='/app/dist/src/';
const {User}=require(base+'common/db/entities/user.entity');
const {UserStatistics}=require(base+'common/db/entities/user-statistics.entity');
const {SprintBattle}=require(base+'common/db/entities/sprint-battle.entity');
const {PushService}=require(base+'modules/push/push.service');
const {SprintService}=require(base+'modules/challenge/sprint.service');
const {SocialService}=require(base+'modules/challenge/social.service');
const {AddChallengePush1795900001000}=require(base+'common/db/migrations/1795900001000-AddChallengePush');
const {AddLiveSocial1792831800000}=require(base+'common/db/migrations/1792831800000-AddLiveSocial');
const binding=(n,revision=1,foreground=false)=>({installation:'00000000-0000-4000-8000-'+String(n).padStart(12,'0'),proof:'a'.repeat(64),revision,platform:'ios',environment:'sandbox',token:n.toString(16).padStart(64,'0'),foreground});
async function run(){
 assert.strictEqual(process.env.PUSH_TEST_ONLY,'1');assert.strictEqual(process.env.PUSH_TEST_DB_HOST,'push-postgres');
 process.env.PUSH_ENABLED='true';
 const db=await createConnection({type:'postgres',host:'push-postgres',port:5432,username:'push_test',database:'push_test',synchronize:true,migrationsRun:false,entities:[base+'common/db/entities/*.entity.js'],logging:false});
 try{
  const m=db.manager,runner=db.createQueryRunner();
  await new AddLiveSocial1792831800000().up(runner);
  const migration=new AddChallengePush1795900001000();await migration.up(runner);await migration.up(runner);await migration.down(runner);await runner.release();
  const users=[];
  for(let i=0;i<3;i++){
   const user=await m.save(User,m.create(User,{email:'push-test-'+i+'@example.invalid',username:'push-test-'+i,provider:'email'}));users.push(user);
   await m.save(UserStatistics,m.create(UserStatistics,{user,xp:75,level:1,timePlayed:123}));
  }
  const [owner,recipient,spare]=users,sent=[];let outcome='sent';
  const provider={send:async(device,message)=>{sent.push({device,message});return outcome;}};
  const push=new PushService(db,provider),push2=new PushService(db,provider),social=new SocialService(db),sprints=new SprintService(db,social,push);
  const register=async(user,body)=>{await push.prepare(body);return push.register(user,body);};
  const device=async n=>(await m.query('SELECT * FROM push_device WHERE id=$1',[binding(n).installation]))[0];
  const count=async()=>Number((await m.query('SELECT COUNT(*) AS n FROM push_job'))[0].n);
  const queue=async(event,user=recipient.id,sender=owner.id)=>db.transaction(manager=>push.enqueue(manager,user,sender,'turn',battle.id,event));
  assert.deepStrictEqual(await register(recipient.id,binding(1)),{registered:true});
  await register(owner.id,binding(2));await register(spare.id,binding(3));
  const request={recipientId:recipient.id,game:'Chain',tier:6,mode:'single',version:2,live:false};
  const battle=await sprints.create(owner.id,request);
  assert.strictEqual((await sprints.create(owner.id,request)).id,battle.id);assert.strictEqual(await count(),1,'Invitation retry must not enqueue twice');
  await Promise.all([push.drain(),push2.drain()]);assert.strictEqual(sent.length,1,'Two workers must claim one event only once');
  await push.drain();assert.strictEqual(sent.length,1);
  await sprints.respond(recipient.id,battle.id,true);await sprints.respond(recipient.id,battle.id,true);
  assert.strictEqual(await count(),2,'Response retry must not enqueue twice');await push.drain();assert.strictEqual(sent.length,2);

  await queue('test:account-change');
  await push.unregister(binding(1,2));
  assert.deepStrictEqual(await push.register(recipient.id,binding(1,1)),{registered:false});
  assert.strictEqual((await device(1)).userId,null,'Late request cannot undo logout');
  assert.deepStrictEqual(await push.register(spare.id,binding(1,3)),{registered:true});
  await push.unregister(binding(1,2));assert.strictEqual((await device(1)).userId,spare.id,'Old logout cannot remove a new account');
  await push.drain();assert.strictEqual(sent.length,2,'Old account job must not reach new owner');
  await assert.rejects(()=>push.register(spare.id,{...binding(1,4),proof:'d'.repeat(64)}));
  await push.register(recipient.id,binding(1,4,true));
  await queue('test:foreground');await push.drain();assert.strictEqual(sent.length,2,'Foreground must defer');
  const deferred=(await m.query('SELECT * FROM push_job WHERE "eventKey"=$1',['test:foreground']))[0];
  assert.strictEqual(deferred.finishedAt,null);assert.strictEqual(deferred.attempts,0);
  await push.register(recipient.id,binding(1,4,false));await m.query('UPDATE push_job SET "nextAt"=0 WHERE id=$1',[deferred.id]);
  await push.drain();assert.strictEqual(sent.length,3,'Background must eventually receive deferred event');

  await queue('test:blocked');await m.query('INSERT INTO player_block ("ownerId","targetId") VALUES ($1,$2)',[recipient.id,owner.id]);
  await push.drain();assert.strictEqual(sent.length,3,'A block must suppress an already queued event');
  await m.query('DELETE FROM player_block');
  for(let i=10;i<15;i++){
   await push.prepare(binding(i));
   await Promise.all([push.register(recipient.id,binding(i,1)),push.unregister(binding(i,2))]);
   assert.strictEqual((await device(i)).userId,null,'Concurrent first registration/revoke must retain logout');
  }
  await push.unregister(binding(99));assert.strictEqual(await device(99),undefined,'Anonymous requests cannot create rows');

  await queue('test:invalid');outcome='invalid';await push.drain();outcome='sent';
  assert.strictEqual((await device(1)).userId,null);assert.strictEqual((await device(1)).token,'');
  assert.deepStrictEqual(await push.register(recipient.id,binding(1,4)),{registered:false});
  await push.register(recipient.id,{...binding(1,5),token:'e'.repeat(64)});
  assert.strictEqual((await device(1)).userId,recipient.id);
  const before=await m.count(SprintBattle);
  await m.query(`CREATE FUNCTION push_test_fail() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN IF NEW."userId"=${spare.id} AND NEW."senderId"=${owner.id} THEN RAISE EXCEPTION 'synthetic push queue failure'; END IF; RETURN NEW; END $$`);
  await m.query('CREATE TRIGGER push_test_fail BEFORE INSERT ON push_job FOR EACH ROW EXECUTE FUNCTION push_test_fail()');
  await assert.rejects(()=>sprints.create(owner.id,{...request,recipientId:spare.id}),/synthetic push queue failure/);
  assert.strictEqual(await m.count(SprintBattle),before,'Invitation and event must roll back together');
  for(const user of users){const stats=await m.findOne(UserStatistics,{where:{user}});assert.strictEqual(stats.xp,75);assert.strictEqual(stats.timePlayed,123);}
  // Version3 drafts must not notify or publish until their receipt commits.
  await m.query('DELETE FROM sprint_battle');
  const beforeDraft=await count();
  const draft=await sprints.create(owner.id,{...request,recipientId:spare.id,version:3});
  assert.strictEqual(draft.state.invitation,'preparing');assert.strictEqual(await count(),beforeDraft);
  await sprints.start(owner.id,draft.id);
  await m.query("UPDATE sprint_battle SET state=jsonb_set(state,ARRAY['legs','0','starts',$1::text],to_jsonb($2::bigint)) WHERE id=$3",[String(owner.id),Date.now()-90001,draft.id]);
  const receipt={completed:0,correct:0,turns:0,errors:0,roundMs:[],trace:[]};
  await assert.rejects(()=>sprints.submit(owner.id,draft.id,0,receipt),/synthetic push queue failure/);
  assert.strictEqual((await sprints.read(owner.id,draft.id)).state.invitation,'preparing');
  assert.strictEqual((await sprints.list(spare.id)).length,0);assert.strictEqual(await count(),beforeDraft);
  assert.strictEqual((await m.findOne(UserStatistics,{where:{user:owner}})).timePlayed,123,'Failed publication rolls back receipt statistics');
  await m.query('DROP TRIGGER push_test_fail ON push_job');
  await sprints.submit(owner.id,draft.id,0,receipt);await sprints.submit(owner.id,draft.id,0,receipt);
  assert.strictEqual((await sprints.read(owner.id,draft.id)).state.invitation,'pending');assert.strictEqual(await count(),beforeDraft+1);
  assert.strictEqual((await m.findOne(UserStatistics,{where:{user:owner}})).timePlayed,213,'Publication and invitation queue commit once');
  await m.delete(User,users.map(user=>user.id));
  assert.strictEqual((await m.query('SELECT COUNT(*)::int AS n FROM push_device WHERE "userId" IS NOT NULL OR token<>\'\''))[0].n,0);
  assert.strictEqual(await count(),0,'Account deletion must cascade to tokens and jobs');
  console.log('PUSH_POSTGRES_PASSED: real invitation/response hooks, deduplication, worker concurrency, account changes, logout races, foreground deferral, blocks, invalid tokens, refresh, transactional rollback, v3 draft privacy/atomic publication and account deletion. No provider network or production data.');
 }finally{await db.close();}
}
run().catch(error=>{console.error('PUSH_POSTGRES_FAILED:',error.message);process.exitCode=1;});
