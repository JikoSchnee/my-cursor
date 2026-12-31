const $=id=>document.getElementById(id),panel=$('panel'),talk=$('talk'),buddy=$('buddy');
const paths={moon:'M21 13A9 9 0 1 1 11 3a8 8 0 0 0 10 10Z',sun:'M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1 1m12 12 1 1M5 19l1-1M18 6l1-1',download:'M12 3v12m-5-5 5 5 5-5M4 15v5h16v-5',github:'M9 22v-4c-5 2-4-2-7-2m13 6v-4q0-2-1-2c7-1 9-6 6-10l-.2-4-4 2q-4-1-8 0L4 2v4c-3 4-1 9 6 10q-1 0-1 2',paw:'M5 16Q12 4 19 16Q22 23 12 20Q2 23 5 16ZM5 10a1.6 2 0 1 1-3 0 1.6 2 0 1 1 3 0M10 5a1.6 2 0 1 1-3 0 1.6 2 0 1 1 3 0M17 5a1.6 2 0 1 1-3 0 1.6 2 0 1 1 3 0M22 10a1.6 2 0 1 1-3 0 1.6 2 0 1 1 3 0',audio:'M3 10v4m4-8v12m5-15v18m5-14v10m4-7v4',pause:'M8 5v14M16 5v14',play:'M6 4v16l13-8Z',settings:'M3 7h4m5 0h9M3 17h9m5 0h4M12 7a2.5 2.5 0 1 1-5 0 2.5 2.5 0 1 1 5 0M17 17a2.5 2.5 0 1 1-5 0 2.5 2.5 0 1 1 5 0',full:'M3 9V4h5m8 0h5v5M3 15v5h5m8 0h5v-5'};
const icon=k=>'<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="'+(k=='pause'?4:2)+'" stroke-linejoin="round" stroke-linecap="round"><path d="'+paths[k]+'"/></svg>';
for(let el of document.querySelectorAll('[data-icon]')){
 el.innerHTML=icon(el.dataset.icon)+el.innerHTML;
 if(el.tagName=='A'){if(el.dataset.url){el.href=el.dataset.url;el.title=el.title.split(' ·')[0]}else el.setAttribute('aria-disabled',true)}
}
const defaults={size:170,delay:3,gap:60,sense:1,volume:65,night:true};let cfg={...defaults};
const isCard=document.body.classList.contains('card');
if(isCard) Object.assign(cfg,{night:false,size:200,gap:32,sense:2});
else try{Object.assign(cfg,JSON.parse(localStorage.suluo))}catch{}
function save(){if(!isCard)try{localStorage.suluo=JSON.stringify(cfg)}catch{}}
function theme(){document.body.classList.toggle('night',cfg.night);$('theme').innerHTML=icon(cfg.night?'sun':'moon');$('theme').title=cfg.night?'切换白天':'切换夜晚';landscape(cfg.night)}
theme();$('theme').onclick=()=>{cfg.night=!cfg.night;save();theme()};
if(!isCard){
$('full').onclick=async()=>{try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen()}catch{say('当前浏览器不支持全屏')}};
document.onfullscreenchange=()=>$('full').innerHTML=icon('full')+(document.fullscreenElement?'退出':'全屏');
}
const files={13:'你好我是天素罗',1:'欧耶',2:'欧耶 2',9:'哭哭',16:'小脑袋特别晕',12:'天素罗饱饱想要给你一拳',23:'希望你能睡个好觉',34:'哭泣（循环）'};
let sound=new Audio(),current=0,audition=false,unlocked=false,paused=false;
function volume(){sound.volume=cfg.volume*(cfg['v'+current]??100)/10000}
function stop(){sound.pause();current=0;audition=false;document.querySelectorAll('[data-file]').forEach(b=>b.classList.remove('on'))}
function play(id,test=false){stop();current=id;audition=test;sound.src=String(id).padStart(2,'0')+'.wav';sound.loop=id==9&&!test;volume();sound.play().catch(()=>{});document.querySelector('[data-file="'+id+'"]')?.classList.add('on')}
sound.onended=stop;
function enable(){if(!unlocked){unlocked=true;if(!paused)play(13)}}
if(isCard)world.addEventListener('pointerdown',enable);
else{addEventListener('pointerdown',enable);addEventListener('keydown',enable)}
const names='吃薯片 走路 转身 哭着跑 猛跳 抬左脚 抬右脚 原地跳 注视 顺时针 逆时针 晕倒 敲键盘'.split(' '),turns=()=>[3,2,1.5][cfg.sense];
function closePanel(){if(audition)stop();panel.hidden=true;panel.dataset.page='';document.querySelectorAll('footer button').forEach(b=>b.classList.remove('on'))}
function slider(key,text,min,max,unit){let label=document.createElement('label');label.innerHTML=text+'<input type="range" aria-label="'+(files[key.slice(1)]||key)+'" min="'+min+'" max="'+max+'" value="'+(cfg[key]??100)+'"><output></output>';panel.append(label);let input=label.querySelector('input');function show(){label.lastChild.textContent=key=='sense'?['低','标准','高'][cfg.sense]:input.value+unit}show();input.oninput=()=>{cfg[key]=+input.value;show();volume();save()}}
function openPanel(k){let same=panel.dataset.page==k;closePanel();if(same)return;
 panel.hidden=false;panel.dataset.page=k;$(k).classList.add('on');panel.innerHTML='<h3>'+({actions:'动作体验',voices:'语音库',settings:'桌宠设置'})[k]+'<button aria-label="关闭">✕</button></h3>';panel.querySelector('button').onclick=closePanel;
 if(k=='actions'){
 let hints=['待机 '+cfg.delay+' 秒','移动鼠标','改变方向','快速移动','甩远鼠标','按住左键','按住右键','按下中键','按住左右任一键拖动','滚轮向上','滚轮向下','快速画 '+turns()+' 圈','键盘输入'];let grid=document.createElement('div');grid.className='grid';panel.append(grid);
 names.forEach((name,i)=>{let b=document.createElement('button');b.innerHTML=name+'<small>'+hints[i]+'</small>';grid.append(b);b.onclick=()=>{closePanel();demo(i)}})
 }else if(k=='voices'){
 slider('volume','<span>总音量</span>',0,100,'%');for(let id of [13,1,2,9,16,12,23,34]){slider('v'+id,'<button data-file="'+id+'">'+files[id]+'</button>',0,100,'%');panel.lastChild.firstChild.onclick=()=>audition&&current==id?stop():play(id,true)}
 }else{slider('size','<span>大小</span>',50,200,'%');slider('delay','<span>待机时间</span>',1,60,' 秒');slider('gap','<span>跟随距离</span>',30,180,' px');slider('sense','<span>晕倒灵敏度</span>',0,2,'');panel.insertAdjacentHTML('beforeend','<button id="reset">恢复默认</button>');$('reset').onclick=()=>{cfg={...defaults,night:cfg.night};save();volume();closePanel();openPanel(k)}}}
if(!isCard)for(let k of ['actions','voices','settings'])$(k).onclick=()=>openPanel(k);
function pausePet(value){paused=value;stop();$('pause').innerHTML=icon(value?'play':'pause')+(value?'继续':'暂停');talk.hidden=!value;talk.textContent='已暂停'}
if(!isCard)$('pause').onclick=()=>{closePanel();pausePet(!paused)};
