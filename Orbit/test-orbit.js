const assert=require('node:assert/strict'),fs=require('fs'),vm=require('vm');
const {fitBounds}=require('./src/core/orbit-size');
for(const [width,height] of [[1280,680],[1920,1040],[960,540],[800,1180]]){
 for(const landscape of [true,false]){
  let last=0;
  for(const scale of [.55,.78,.96]){
   const b=fitBounds({x:-width,y:30,width,height},landscape,scale);
   assert(b.x>=-width && b.x+b.width<=0 && b.y>=30 && b.y+b.height<=height+30);
   assert(b.width*b.height>last);last=b.width*b.height;
  }
 }
}
const source=fs.readFileSync(__dirname+'/src/main.js','utf8');
const actions=[],handlers={};
let response=1,fail=false,menu;
const win={webContents:{},getBounds:()=>({}),setBounds:b=>actions.push(b.width>b.height?'wide':'tall'),isMaximized:()=>false,isAlwaysOnTop:()=>false};
const ctx={launchInFlight:null,wheelRouter:null,deviceSize:{},require:require("module").createRequire(__dirname+"/src/main.js"),appWin:{isOpen:true,win,pkg:'test',state:{ready:true,landscape:false},setState(s){Object.assign(this.state,s)},scheduleFit(){},showWaiting(){this.state.ready=false},agent:{detach:async()=>{}},embed:async()=>true},
screen:{getDisplayMatching:()=>({workArea:{x:0,y:0,width:1600,height:900}})},
dialog:{showMessageBox:async()=>({response}),showErrorBox:()=>actions.push('error')},
store:{upsertApp:r=>actions.push(r.orientationOverride),getApp:()=>({package:'test'}),saveSettings:()=>{}},
runtime:{stop:async()=>{actions.push('stop')},client:()=>({isOnline:async()=>false}),ensure:async()=>({ok:!fail,client:{resetDisplayOverrides:async()=>true,startApp:async pkg=>actions.push('start '+pkg)}})},
attachAppWindow:async()=>{actions.push('attach');return true},setTimeout:f=>f(),send(){},appLog(){},
ipcMain:{handle:(k,f)=>handlers[k]=f},Menu:{buildFromTemplate:t=>({popup(){menu=t}})}};
function fn(name){let i=source.indexOf('async function '+name+'(');return source.slice(i,source.indexOf('\n}',i)+2)}
vm.runInNewContext(source.slice(source.indexOf('const { fitBounds }'),source.indexOf('\n});',source.indexOf("ipcMain.handle('orbit:size'"))+4)+'\n'+fn('restartForOrientation'),ctx);
(async()=>{
 await ctx.rotateCurrentApp();assert.deepEqual(actions,[]);
 response=0;await Promise.all([ctx.rotateCurrentApp(),ctx.rotateCurrentApp()]);
 assert.deepEqual(actions,['landscape','wide','stop','start test','attach']);
 assert(ctx.appWin.state.landscape);
 actions.length=0;await ctx.rotateCurrentApp();assert.deepEqual(actions,['portrait','tall','stop','start test','attach']);
 handlers['orbit:size']({sender:win.webContents});assert.equal(menu.length,3);menu[0].click();
 fail=true;await ctx.rotateCurrentApp();assert.equal(actions.at(-1),'error');
 console.log('Passed 24 geometry cases, cancel, duplicate click, both rotation directions, relaunch, menu and restart failure.');
})().catch(e=>{console.error(e);process.exitCode=1});


