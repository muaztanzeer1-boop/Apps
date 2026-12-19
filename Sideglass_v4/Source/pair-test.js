const fs=require('fs'), vm=require('vm'),assert=require('assert');
const address=fs.readFileSync('local-test','utf8').trim().replace(' ','#');
const location=new URL(address);
const nodes={};
const ctx={location,innerWidth:1280,innerHeight:720,history:{replaceState(){location.hash=''}},document:{documentElement:{},body:{style:{}},getElementById(id){return nodes[id]||(nodes[id]={style:{}})}},clearTimeout:()=>0,setTimeout:()=>0};
ctx.window=ctx;
ctx.XMLHttpRequest=class {
 open(method,url){this.url=new URL(url,location);this.method=method;this.headers={}}
 setRequestHeader(k,v){this.headers[k]=v}
 async send(data){
  const response=await fetch(this.url,{method:this.method,headers:this.headers,body:data});
  this.status=response.status;this.responseText=await response.text();this.onload();
  assert.equal(this.status,200);assert.equal(location.hash,'');assert.equal(nodes.join.style.display,'none');
  const native=this.responseText.includes(' png ');
  if(native){
   assert(nodes.picture.src.includes('/still?'));assert(nodes.details.innerText.includes('Lossless PNG'));
   ctx.devicePixelRatio=2;ctx.innerWidth=800;ctx.innerHeight=360;
   nodes.zoom.onclick();assert(ctx.zoom>0);
   const event=x=>({preventDefault(){},touches:[{clientX:x,clientY:100},{clientX:x+50,clientY:80}]});
   nodes.v.ontouchstart(event(200));nodes.v.ontouchmove(event(175));if(ctx.sourceW>1600)assert(ctx.panX===-25);
   while(ctx.zoom)nodes.zoom.onclick();assert.equal(ctx.panX,0);
   console.log('Native mobile fallback, zoom and pan passed');return
  }
  assert(nodes.picture.src.includes('/live?'));
  const stream=await fetch(new URL(nodes.picture.src,location));
  assert(stream.ok);const reader=stream.body.getReader();let packet=await reader.read();
  assert(Buffer.from(packet.value).toString().startsWith('--frame'));await reader.cancel();
  nodes.full.onclick();assert(nodes.msg.innerText.includes('unavailable'));ctx.document.documentElement.requestFullscreen=()=>{ctx.document.fullscreenElement=true};nodes.full.onclick();assert(ctx.document.fullscreenElement);nodes.scale.onclick();assert(nodes.scale.innerText==='Fill');nodes.scale.onclick();assert(nodes.scale.innerText==='Stretch');console.log('Automatic QR login and live stream passed');
 }
};
(async()=>{let page=await (await fetch(location)).text();vm.runInNewContext(page.split('<script>')[1].split('</script>')[0],ctx);})();


