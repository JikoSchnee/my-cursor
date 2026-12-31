const ctx=$('pet').getContext('2d'),images={},tau=Math.PI*2,clamp=(v,a,b)=>Math.min(b,Math.max(a,v));
const compact=document.body.classList.contains('card');
function sheet(k){
 if(!images[k]){
  const img=images[k]=new Image();
  const path=compact?'card/'+k:k;
  img.src=path+'.webp'+(compact?'?v=4':k==='keys'?'?v=2':'');
 }
 return images[k];
}
const front=new Image();front.src='avatar.png';
sheet('idle');if(!compact)sheet('chips');
let x=innerWidth/2,y=innerHeight*.51,mx=x,my=y,angle=0,phase=0,quiet=0,last=performance.now(),held=0,foot=0,typing=0,spin=0,jump=0,preview=-1,t=0,nextIdle=0,cool=0,path=[],timer,moving=false;
if(!compact&&matchMedia('(pointer:coarse)').matches)talk.textContent='滑动屏幕，我会跟着你哦！';
function say(msg){clearTimeout(timer);talk.textContent=msg;talk.hidden=false;timer=setTimeout(()=>{if(!paused)talk.hidden=true},2500)}
function center(){x=mx=innerWidth/2;y=my=innerHeight*.51;angle=0}
addEventListener('resize',()=>{theme();center()});
function demo(id,auto=false){if(paused)pausePet(false);if(!auto)center();preview=id;t=quiet=jump=spin=typing=foot=0;path=[];say(names[id]);let idSound=[12,0,0,9,9,1,2,1,0,0,0,16,9][id];stop();if(idSound)play(idSound);if(id==11)sheet('dizzy')}
function gesture(e){let now=e.timeStamp;while(path.length&&now-path[0].time>(compact?1800:1150))path.shift();
 let a=path.at(-1);
 if(!a){path.push({x:mx,y:my,time:now,change:0,dist:0});return}
 let dx=mx-a.x,dy=my-a.y,dist=Math.hypot(dx,dy);if(dist<6)return;
 let dir=Math.atan2(dy,dx),change=a.dir===undefined?0:Math.atan2(Math.sin(dir-a.dir),Math.cos(dir-a.dir));
 if(dist>350||Math.abs(change)>1.65)path=[];
 path.push({x:mx,y:my,time:now,dir,change:change||0,dist:dist||0});let total=0,sum=0,length=0;for(let p of path){total+=p.change;sum+=Math.abs(p.change);length+=p.dist}
 if(Math.abs(total)>turns()*tau-.12&&length>375*turns()&&Math.abs(total)>.82*sum){cool=4.5;demo(11,true)}}
function active(){if(paused||preview>=0)return false;quiet=0;talk.hidden=true;return true}
if(!compact){
world.onpointermove=e=>{if(!panel.hidden||!active())return;mx=e.clientX;my=e.clientY;if(!held&&!cool)gesture(e)};
world.onpointerdown=e=>{e.preventDefault();if(!panel.hidden){closePanel();return}if(!active())return;world.setPointerCapture(e.pointerId);mx=e.clientX;my=e.clientY;path=[];if(e.pointerType=='touch')return;
 if(e.button==1)jump=.384;else{held=e.button==2?13:15;foot=.15}play(Math.random()<.5?1:2)};
world.onpointercancel=world.onpointerup=window.onblur=()=>held=0;
}
world.oncontextmenu=e=>e.preventDefault();
world.onwheel=e=>{e.preventDefault();if(active())spin=clamp(spin+Math.sign(e.deltaY),-2,2)};
addEventListener('keydown',e=>{if(e.key=='Escape'){closePanel();return}if(e.target.tagName=='INPUT'||e.ctrlKey||e.metaKey||e.altKey)return;if(panel.hidden&&active())typing=.62});
document.onvisibilitychange=()=>{if(document.hidden)stop()};
function tick(now){requestAnimationFrame(tick);let dt=Math.min(.05,(now-last)/1000);last=now;if(paused||document.hidden)return;
 let size=Math.min(cfg.size*1.12,innerHeight*.42,innerWidth*.56),pad=size*.38;
 let dx=mx-x,dy=my-y,d=Math.hypot(dx,dy),gap=cfg.gap,pose=0,index=0,lift=0,rate=.55;
 cool=Math.max(0,cool-dt);t+=dt;phase+=dt;
 if(preview>=0){
 let i=preview;pose=['snack',1,0,2,5,15,13,3,15,0,0,'fall','type'][i];rate=[1,1.6,1,3,1,1,1,1,1,1,1,1,2.5][i];
 angle=i==2||i==8?Math.sin(t*3)*1.6:i==9?tau*t:i==10?-tau*t:i==11?Math.min(t,.86)*(1-Math.min(t,.86)/1.72)*14:0;
 if(t>(i==0?2.8:i==11?1.93:2.1)){preview=-1;talk.hidden=true;angle=0;stop();return}
 }else{
 quiet+=dt;typing=Math.max(0,typing-dt);foot=Math.max(0,foot-dt);
 moving=d>gap+(moving?.1:9);let target=quiet>1.2&&!moving?0:d>12?Math.atan2(-dx,dy):angle;
 let delta=Math.atan2(Math.sin(target-angle),Math.cos(target-angle));
 if(spin){let step=Math.sign(spin)*Math.min(Math.abs(spin),dt*2.25);angle+=step*tau;spin-=step;quiet=0}
 else{
 angle+=clamp(delta*Math.min(dt*20,1),-dt*15,dt*15);
 if(held||foot){pose=held||lastFoot;lastFoot=pose;quiet=0}
 else if(jump){pose=3;jump=Math.max(0,jump-dt);quiet=0}
 else if(moving){quiet=0;pose=d>gap+450?5:d>gap+124?2:1;let speed=Math.min(pose==5?780:1900,100+3.4*(d-gap))*Math.max(0,Math.cos(delta));let f=Math.min(d-gap,dt*speed)/d;x+=dx*f;y+=dy*f;rate=Math.min(3.2,speed/115)}
 else if(typing){pose='type';rate=2.5;quiet=0}else if(quiet>=cfg.delay)pose='snack';
 }
 if(unlocked&&!audition){let cry=pose==2||pose==5||pose=='type';if(cry&&current!=9)play(9);if(!cry&&current==9)stop();if(pose!='snack'&&[12,23].includes(current))stop();if(pose=='snack'&&now>nextIdle){play(Math.random()<.5?12:23);nextIdle=now+60000+Math.random()*60000}}
 }
 let view=(Math.round(angle*48/tau)%48+48)%48;
 if(pose!==prevPose||t===dt&&preview>=0)phase=0;prevPose=pose;
 let frame=Math.floor(phase*rate*12)%12;
 if(pose==3||pose==5){let p=pose==3&&preview<0?1-jump/.384:phase/.384%1;frame=Math.floor(p*12);lift=68*4*p*(1-p)}
 let key='idle';index=view;
 if(pose=='snack'){key='chips';index=Math.floor(phase*60)%168}
 else if(pose=='type'){key='keys';index=frame}
 else if(pose=='fall'){if(t>.32){key='dizzy';index=Math.floor(t*60)}}
 else if(pose){
  const dir=Math.round(view/2)%24,footPose=pose==13||pose==15;
  const step=footPose?Math.min(4,Math.floor(phase*60)):frame;
  if(compact){
   // Card sheets store 12 directions with 6 motion frames or 5 foot frames each.
   key='move'+pose;
   index=(Math.round(view/4)%12)*(footPose?5:6)+(footPose?step:Math.floor(step/2));
  }else{
   key='move'+pose+'-'+Math.floor(dir/6);
   index=dir%6*(footPose?5:12)+step;
  }
 }
 // The card keeps every third 60 fps frame to limit decoded image size.
 if(compact&&(key==='chips'||key==='dizzy'))index=Math.floor(index/3);
 let img=sheet(key);
 if(!img.complete||!img.naturalWidth){img=sheet('idle');index=view}
 if(img.complete&&img.naturalWidth){
  ctx.clearRect(0,0,256,256);
  const cell=img.naturalWidth/12;
  ctx.drawImage(img,index%12*cell,Math.floor(index/12)*cell,cell,cell,0,0,256,256);
 }else if(front.naturalWidth){ctx.clearRect(0,0,256,256);ctx.drawImage(front,0,0)}
 buddy.style.width=size+'px';buddy.style.left=clamp(x,pad,innerWidth-pad)+'px';buddy.style.top=clamp(y-lift,pad,innerHeight-pad)+'px';
}
let prevPose,lastFoot=15;requestAnimationFrame(tick);
