// Disposable PostgreSQL and the exact production Node image. Never production accounts/data.
require('reflect-metadata');
require('tsconfig-paths').register({baseUrl:'/app/dist/src',paths:{'~*':['*']}});
const assert=require('assert'),{createConnection}=require('typeorm');
const base='/app/dist/src/';
const {User}=require(base+'common/db/entities/user.entity');
const {UserStatistics}=require(base+'common/db/entities/user-statistics.entity');
const {SprintBattle}=require(base+'common/db/entities/sprint-battle.entity');
const {SprintService}=require(base+'modules/challenge/sprint.service');
const {SprintController}=require(base+'modules/challenge/sprint.controller');
const {SocialService}=require(base+'modules/challenge/social.service');
const {AddLiveSocial1792831800000}=require(base+'common/db/migrations/1792831800000-AddLiveSocial');
const empty=()=>({completed:0,correct:0,turns:0,errors:0,roundMs:[],trace:[]});
async function run(){
 assert.strictEqual(process.env.CHALLENGE_TEST_ONLY,'1');assert.strictEqual(process.env.CHALLENGE_TEST_DB_HOST,'challenge-postgres');
 const db=await createConnection({type:'postgres',host:'challenge-postgres',port:5432,username:'challenge_test',database:'challenge_test',synchronize:true,migrationsRun:false,entities:[base+'common/db/entities/*.entity.js'],logging:false});
 const realNow=Date.now;let now=realNow();Date.now=()=>now;
 try{
  const m=db.manager,runner=db.createQueryRunner();await new AddLiveSocial1792831800000().up(runner);await runner.release();
  const players=[];for(let i=0;i<3;i++){const user=await m.save(User,m.create(User,{email:'challenge-test-'+i+'@example.invalid',username:'challenge-test-'+i,provider:'email'}));players.push(user);await m.save(UserStatistics,m.create(UserStatistics,{user,xp:75,level:1,timePlayed:123}));}
  const [a,b,c]=players,social=new SocialService(db),service=new SprintService(db,social),controller=new SprintController(service);
  const request=(extra={})=>Object.assign({recipientId:b.id,game:'Chain',tier:6,mode:'single',version:3,live:false},extra);
  const stats=async user=>m.findOne(UserStatistics,{where:{user}});
  const fresh=async()=>{await m.query('DELETE FROM sprint_battle');await m.query('DELETE FROM player_block');};
  const record=async(id,user=a.id,result=empty())=>{await service.start(user,id);now+=90000;return service.submit(user,id,0,result);};
  let draft=await service.create(a.id,request());assert.strictEqual(draft.state.invitation,'preparing');
  assert.strictEqual((await service.list(a.id)).length,1);assert.strictEqual((await service.list(b.id)).length,0);
  for(const operation of [()=>service.read(b.id,draft.id),()=>service.start(b.id,draft.id),()=>service.respond(b.id,draft.id,true)])await assert.rejects(operation,error=>error.status===404);
  const copies=await Promise.all([service.create(a.id,request()),service.create(a.id,request())]);assert(copies.every(value=>value.id===draft.id));
  await assert.rejects(()=>service.create(b.id,request({recipientId:a.id})),error=>error.status===409);
  const started=await service.start(a.id,draft.id),firstStart=started.state.legs[0].starts[a.id];now+=1000;
  assert.strictEqual((await service.start(a.id,draft.id)).state.legs[0].starts[a.id],firstStart,'Retries keep the original deadline');
  await assert.rejects(()=>service.submit(a.id,draft.id,0,empty()),error=>error.status===409);
  now=firstStart+90000;const published=await service.submit(a.id,draft.id,0,empty());
  assert.strictEqual(published.state.invitation,'pending');assert.strictEqual((await service.list(b.id))[0].id,draft.id);
  await service.submit(a.id,draft.id,0,empty());assert.strictEqual((await stats(a)).timePlayed,213,'Recorded round charged only once');
  const altered=empty();altered.errors=1;await assert.rejects(()=>service.submit(a.id,draft.id,0,altered),error=>error.status===409);
  await service.respond(b.id,draft.id,false);await service.respond(b.id,draft.id,false);
  for(const user of players){const value=await stats(user);assert.strictEqual(value.numberOfChallenges,0);assert.strictEqual(value.numberOfLossChallenges,0);assert.strictEqual(value.xp,75);}
  console.log('CHALLENGE_POSTGRES_PRIVATE_ROUND_PASSED: private draft, access control, concurrent retry, fixed clock, atomic publication, idempotent receipt and rejection without losses.');

  const hidden=async id=>{assert.strictEqual((await service.list(b.id)).length,0);await assert.rejects(()=>service.read(b.id,id),error=>error.status===404);};
  await fresh();draft=await service.create(a.id,request());await assert.rejects(()=>service.create(a.id,request({live:true})),error=>error.status===409);await service.cancel(a.id,draft.id);assert.strictEqual((await service.read(a.id,draft.id)).state.invitation,'withdrawn');assert.strictEqual((await stats(a)).numberOfLossChallenges,0);await hidden(draft.id);
  await fresh();draft=await service.create(a.id,request());now+=86400001;assert.strictEqual((await service.read(a.id,draft.id)).state.invitation,'expired');await hidden(draft.id);
  await fresh();draft=await service.create(a.id,request());await social.block(b.id,a.id,true);assert.strictEqual((await service.read(a.id,draft.id)).state.invitation,'blocked');await hidden(draft.id);
  await fresh();draft=await service.create(a.id,request({mode:'match'}));await record(draft.id);await service.respond(b.id,draft.id,true);
  let current=await record(draft.id,b.id);assert.strictEqual(current.state.chooser,b.id);assert.strictEqual(current.state.legs.length,1);
  await assert.rejects(()=>service.choose(a.id,draft.id,'Flash'),error=>error.status===409);
  current=await service.choose(b.id,draft.id,'Flash');assert.strictEqual(current.state.legs.length,2);assert.strictEqual(current.state.legs[1].pacer,b.id);
  console.log('CHALLENGE_POSTGRES_MATCH_PASSED: withdraw, expiry, block, only first leg before invitation and recipient chooses the next game.');

  await fresh();await social.heartbeat(b.id,{active:true,visible:true});await social.heartbeat(a.id,{active:true,visible:false,friendsVisible:false});
  let live=await service.create(a.id,request({live:true}));assert.strictEqual(live.state.live,true);assert.strictEqual(live.state.invitation,'pending');
  await assert.rejects(()=>service.start(a.id,live.id),error=>error.status===409);
  // The explicit Live request survives changing presence while the invitation is open.
  await social.heartbeat(b.id,{active:false,visible:false});live=await service.respond(b.id,live.id,true);assert.strictEqual(live.state.live,true);
  live=await service.start(a.id,live.id);assert.strictEqual(live.state.legs[0].liveStart,undefined);assert.strictEqual(live.state.legs[0].starts[a.id],undefined);
  now+=15000;live=await service.read(a.id,live.id);assert.strictEqual(live.state.live,true);assert.strictEqual(live.state.done,false);
  live=await service.start(b.id,live.id);const start=now+4000;
  assert.strictEqual(live.state.legs[0].liveStart,start);assert.strictEqual(live.state.legs[0].starts[a.id],start);assert.strictEqual(live.state.legs[0].starts[b.id],start);
  const view=await controller.read(a,live.id);assert.strictEqual(view.legs[0].ownerReady,true);assert.strictEqual(view.legs[0].recipientReady,true);
  await assert.rejects(()=>service.progress(a.id,live.id,{legIndex:0,ms:0,units:0}),error=>error.status===409);
  now+=1000;assert.strictEqual((await service.start(a.id,live.id)).state.legs[0].liveStart,start,'Retry cannot reschedule common countdown');
  now=start+1000;await service.progress(a.id,live.id,{legIndex:0,ms:1000,units:1});await service.progress(b.id,live.id,{legIndex:0,ms:1000,units:2});
  await assert.rejects(()=>service.progress(a.id,live.id,{legIndex:0,ms:1000,units:0}),error=>error.status===400);
  now=start+90000;await service.submit(a.id,live.id,0,empty());current=await service.submit(b.id,live.id,0,empty());assert.strictEqual(current.state.done,true);
  console.log('CHALLENGE_POSTGRES_LIVE_PASSED: explicit acceptance, no silent fallback, both loaded before common 4-second countdown, full 90 seconds, ready flags and monotonic live progress.');

  await fresh();await assert.rejects(()=>service.create(a.id,request({live:true})),error=>error.status===409);
  await social.heartbeat(b.id,{active:true,visible:true});live=await service.create(a.id,request({live:true}));await service.respond(b.id,live.id,true);await service.start(a.id,live.id);now+=60001;
  current=await service.read(a.id,live.id);assert.strictEqual(current.state.done,true);assert.strictEqual(current.state.endReason,'connection');assert.strictEqual(current.state.forfeitedId,b.id);
  await fresh();let legacy=await service.create(a.id,request({version:2}));assert.strictEqual(legacy.state.invitation,'pending');await service.respond(b.id,legacy.id,true);await record(legacy.id);await record(legacy.id,b.id);
  legacy=await service.create(a.id,request({version:2}));assert.strictEqual(legacy.state.done,false,'Completed matches permit rematches');
  console.log('CHALLENGE_POSTGRES_COMPATIBILITY_PASSED: explicit unavailable-Live error, readiness timeout, v2 asynchronous flow and rematches.');
 }finally{Date.now=realNow;await db.close();}
}
run().catch(error=>{console.error('CHALLENGE_POSTGRES_FAILED:',error.stack);process.exitCode=1;});
