const doubleTapMs=300, holdMs=550;
let press, pendingTap;

function cancelGesture(){
  clearTimeout(press?.timer);
  clearTimeout(pendingTap?.timer);
  press=pendingTap=null;
  path=[];
}

function raiseFoot(right){
  pendingTap=null;
  if(!active())return;
  lastFoot=right?13:15;
  foot=.65;
  jump=phase=0;
  play(right?2:1,true);
  say(right?'抬右脚！':'抬左脚！');
}

world.onpointerdown=e=>{
  e.preventDefault();
  if(!e.isPrimary){cancelGesture();return}
  if(e.button!==0 || !active())return;
  world.setPointerCapture(e.pointerId);
  const second=pendingTap && Math.hypot(e.clientX-pendingTap.x,e.clientY-pendingTap.y)<36;
  if(pendingTap&&!second){clearTimeout(pendingTap.timer);raiseFoot(false)}
  cancelGesture();
  press={id:e.pointerId,x:e.clientX,y:e.clientY,second:!!second};
  press.timer=setTimeout(()=>{
    press.long=true;
    foot=0;
    jump=.384;
    play(1,true);
    say('跳起来！');
  },holdMs);
};

world.onpointermove=e=>{
  if(press?.id!==e.pointerId || !active())return;
  if(!press.drag && Math.hypot(e.clientX-press.x,e.clientY-press.y)<12)return;
  clearTimeout(press.timer);
  press.drag=true;
  foot=0;
  mx=e.clientX;
  my=e.clientY;
  if(!cool)gesture(e);
};

world.onpointerup=e=>{
  if(press?.id!==e.pointerId)return;
  const tap=press;
  cancelGesture();
  if(tap.drag || tap.long)return;
  if(tap.second)raiseFoot(true);
  else pendingTap={x:tap.x,y:tap.y,timer:setTimeout(()=>raiseFoot(false),doubleTapMs)};
};
world.onpointercancel=cancelGesture;
window.addEventListener('blur',cancelGesture);
document.addEventListener('visibilitychange',cancelGesture);
