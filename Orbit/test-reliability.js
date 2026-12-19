const assert=require('node:assert/strict'),fs=require('fs'),vm=require('vm');
const pointer=require('./src/core/pointer');
const {AdbClient}=require('./src/core/adb');
const {Runtime}=require('./src/core/engine');
async function run(){
 for(const file of fs.readdirSync('src',{recursive:true}).filter(x=>x.endsWith('.js')))new vm.Script(fs.readFileSync('src/'+file,'utf8'),{filename:file});
 let calls=[];
 const mock={shell:async c=>{calls.push(c);return 'en-US'}};
 assert(await AdbClient.prototype.ensureGuestLocale.call(mock,'en-US'));assert(!calls.some(c=>c.includes('put')));
 assert.equal(await AdbClient.prototype.ensureGuestLocale.call(mock,'invalid'),false);
 const boot={client:()=>({isOnline:async()=>true,shell:async()=>''}),waitAndroidReady:async()=>({ok:false}),prepare:async()=>assert.fail('boot not ready')};
 assert.equal((await Runtime.prototype._ensureInner.call(boot,{onLog(){}})).ok,false);
 let n=0;
 const router=new pointer.WheelRouter({getSize:async()=>({width:1280,height:720}),inject:async c=>{assert(pointer.isInputCommand(c));n++}});
 for(let i=0;i<100;i++)router.push({dy:2,nx:.5,ny:.5});
 await router.flush();assert.equal(n,1);
 router.push({dx:20});router.reset();await router.flush();assert.equal(n,1);router.dispose();
 for(const axis of ['dx','dy'])for(const d of [-480,-90,-15,15,90,480]){
  const s=pointer.wheelToSwipe({[axis]:d,width:1280,height:720});
  assert(Math.sign(axis==='dy'?s.y2-s.y1:s.x1-s.x2)===Math.sign(d));
 }
 console.log('All source scripts parsed. Locale, boot readiness, gesture batching, cancellation and 12 directions and distances passed.');
}
run().catch(e=>{console.error(e);process.exitCode=1})
