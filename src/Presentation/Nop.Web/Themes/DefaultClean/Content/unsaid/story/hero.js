(() => {
'use strict';
const page=document.querySelector(".cake-story"), $=q=>page.querySelector(q), cv=$("canvas"), ctx=cv.getContext("2d",{alpha:false});
const titles=["Custom<br><em>heart cakes.</em>","Baked<br><em>to order.</em>","Decorated<br><em>by hand.</em>","Your words<br><em>in icing.</em>"];
const lines=["Choose a cake and add your own message.","We pour the batter into a heart-shaped tin.","We pipe a buttercream border around the heart.","Add a short message like “I miss you” (up to 24 characters)."];
const nums=['I','II','III','IV'];
const base=page.dataset.frames;
const files=[],bound=[0], url=(k,i)=>base+k+'_'+String(i).padStart(3,'0')+'.webp';
for(const [k,len] of [103,120,125,120,90].entries()){
 for(let i=0;i<len;i++)files.push(url(k+1,i));
 bound.push(files.length)
}
const cuts=[0,bound[1],bound[2],bound[4],files.length-1],end=cuts[4];
const portrait=matchMedia('(max-aspect-ratio: 11/10)'),reduced=matchMedia('(prefers-reduced-motion: reduce)');
const clamp=(v,a,b)=>Math.max(a,Math.min(b,v)),smooth=t=>t*t*(3-2*t);
let idleTimer,sharp=false,baseWidth,baseHeight,detailWidth,detailHeight;
function detail(){
 if(pos!==goal||shown<0||detailWidth<=baseWidth||sharp)return;
 const n=Math.floor(shown),a=cache.get(n),b=cache.get(n+1);
 if(!a?.ready)return;
 cv.width=detailWidth;cv.height=detailHeight;
 ctx.imageSmoothingQuality="high";ctx.drawImage(a,0,0,cv.width,cv.height);
 if(shown>n&&b?.ready){ctx.globalAlpha=shown-n;ctx.drawImage(b,0,0,cv.width,cv.height);ctx.globalAlpha=1}
 sharp=true
}
let goal=0,pos=0,last=0,raf=0,shown=-1,chapter=-1,dist=1,direction=1;
const stage=$(".story-stage");
function layout(){
 const r=cv.getBoundingClientRect(),scale=Math.min(Math.max(1,devicePixelRatio),3840/r.width,2160/r.height);
 cv.width=Math.min(1536,Math.round(r.width*scale));cv.height=Math.min(960,Math.round(r.height*scale));
 baseWidth=cv.width;baseHeight=cv.height;detailWidth=Math.round(r.width*scale);detailHeight=Math.round(r.height*scale);sharp=false;
 ctx.imageSmoothingEnabled=true;ctx.imageSmoothingQuality="medium";
 dist=Math.round((portrait.matches?8:10)*end/952*Math.max(640,innerHeight));
 page.style.height=(reduced.matches?0:dist)+stage.offsetHeight+'px';
 shown=-1;scrollPosition();pos=goal;
}
function label(v){
 const pan = smooth(clamp((v-379)/88,0,1));
 cv.style.transform = portrait.matches ? "translateX(" + (-64-11*pan) + "%)" : "translateY(-50%)";

 let i=0;while(i<3&&v>=cuts[i+1])i++;
 if(chapter!==i){
  chapter=i;
  $('.story-line').textContent=lines[i];
  const cta=$('.story-shop');
  cta.href=i===3?page.dataset.frames.split('Themes/')[0]+'signature-hearts':'#bakery';
  cta.firstChild.textContent=i===3?'Choose a heart cake ':'Explore the bakery ';
  cta.lastElementChild.textContent=i===3?'↗':'↓';
  const number=$(".chapter-number");
  number.textContent="Chapter "+nums[i];
  $("h1").innerHTML=titles[i].split("<br>").map(line=>"<span><b>"+line.trim()+"</b></span>").join("");
  if(!reduced.matches) number.animate([{opacity:0,transform:"translateY(8px)"},{opacity:.8,transform:"none"}],{duration:450});
 }
 const a=smooth(clamp(Math.min(i?v-cuts[i]:12,i===3?12:cuts[i+1]-v)/10,0,1));
 $('.story-copy').style.opacity=reduced.matches?1:Math.max(.66,a);
 $('.story-hint').style.opacity=clamp(1-v/18,0,1);
}
const cache=new Map();let active=0;
function request(i){
 if(i<0||i>end||cache.has(i)||active>=6)return;
 const el=new Image();active++;el.decoding='async';cache.set(i,el);
 el.src=files[i];
 el.decode().then(()=>{el.ready=true}).catch(()=>{el.failed=true}).finally(()=>{active--;wake()})
}
function pump(n){
 request(n);if(reduced.matches)return;request(n+1);request(Math.round(goal));
 for(let d=1;d<=(portrait.matches?9:13)&&active<6;d++){request(n+d*direction);if(d<5)request(n-d*direction)}
 for(const k of cache.keys())if(Math.abs(k-n)>(portrait.matches?11:17)&&Math.abs(k-goal)>1)cache.delete(k)
}
function paint(v){
 const n=Math.floor(v),a=cache.get(n),b=cache.get(n+1);
 if(!a?.ready)return false;
 const part=b?.ready&&Math.abs(goal-pos)<4?Math.round((v-n)*60)/60:0;
 if(shown!==n+part){
  if(sharp){cv.width=baseWidth;cv.height=baseHeight;ctx.imageSmoothingQuality='medium';sharp=false}
  clearTimeout(idleTimer);idleTimer=setTimeout(detail,180);
  ctx.globalAlpha=1;ctx.drawImage(a,0,0,cv.width,cv.height);
  if(part){ctx.globalAlpha=part;ctx.drawImage(b,0,0,cv.width,cv.height);ctx.globalAlpha=1}
  shown=n+part;label(shown)
 }
 return true
}
function wake(){if(!raf)raf=requestAnimationFrame(tick)}
function tick(now){
 raf=0;const dt=clamp(now-last,6,33);last=now;
 const d=goal-pos;
 let next=pos+d*(1-Math.exp(-dt/64));
 if(Math.abs(d)<.05||Math.abs(d)>60||reduced.matches)next=goal;
 const n=Math.floor(next);
 pump(n);
 if(paint(next))pos=next;
 else if(Math.abs(d)<60){
  for(let k=1;k<=5;k++){let q=n-direction*k;if((q-pos)*direction>0&&paint(q)){pos=q;break}}
 }
 if(pos!==goal&&!cache.get(n)?.failed)wake()
}
function scrollPosition(){const next=reduced.matches ? end : clamp(-page.getBoundingClientRect().top/dist,0,1)*end;direction=next>=goal?1:-1;goal=next;wake()}
window.addEventListener('scroll',scrollPosition,{passive:true});window.addEventListener('resize',layout);

reduced.addEventListener('change',layout);
layout();label(pos);
const menu=$(".story-menu");
menu.addEventListener("click",event=>{if(event.target.closest("a"))menu.open=false});
document.addEventListener("keydown",event=>{if(event.key==="Escape")menu.open=false});

})();





(() => {
 const root=document.querySelector('.fan');
 const deck=root.querySelector('.fan-deck'),cards=[...deck.children],n=cards.length;
 const caption=root.querySelector('.fan-caption'),link=caption.querySelector('a'),tags=caption.querySelector('p');
 const pages=root.querySelector('.fan-pages'),pause=pages.firstElementChild;
 const reduced=matchMedia('(prefers-reduced-motion: reduce)');
 let target=0,pos=0,frame,timer,drag,visible=false,paused=reduced.matches,active=-1,hover=false;
 const wrap=d=>((d+n/2)%n+n)%n-n/2;
 const dots=cards.map((a,i)=>{
   const dot=document.createElement('button');
   dot.type='button';dot.setAttribute('aria-label',a.dataset.title);
   dot.onclick=()=>go(target+wrap(i-target));
   pages.insertBefore(dot,pause);
   a.draggable=false;
   a.onclick=e=>{if(i!==active){e.preventDefault();go(target+wrap(i-target))}};
   return dot;
 });
 function paint(){
   const current=((Math.round(pos)%n)+n)%n;
   cards.forEach((a,i)=>{
     const d=wrap(i-pos),abs=Math.abs(d);
     a.style.transform='rotate('+d*(innerWidth<640?19:15)+'deg)';
     a.style.opacity=Math.min(1,Math.max(0,(2.5-abs)*2));
     a.style.zIndex=Math.round(20-abs*4);
     a.style.pointerEvents=abs>=2.5?'none':'auto';
     a.tabIndex=i===current?0:-1;
     dots[i].setAttribute('aria-pressed',String(i===current));
   });
   if(active===current)return;
   active=current;
   const card=cards[active];
   link.href=card.href;link.textContent=card.dataset.title+' ↗';
   tags.textContent=card.dataset.detail;
   if(!reduced.matches)link.parentElement.animate([{opacity:0,transform:'translateY(6px)'},{opacity:1,transform:'none'}],{duration:350});
 }
 function schedule(){
   clearTimeout(timer);
   if(visible&&!hover&&!paused&&!drag&&!document.hidden&&!root.matches(':focus-within'))
     timer=setTimeout(()=>go(target+1),4300);
 }
 function go(to){
   cancelAnimationFrame(frame);target=to;
   const from=pos,start=performance.now();
   function tick(now){
     const u=reduced.matches?1:Math.min(1,Math.max(0,(now-start)/800));
     pos=from+(to-from)*(.5-.5*Math.cos(Math.PI*u));paint();
     if(u<1)frame=requestAnimationFrame(tick);
   }
   tick(start);schedule();
 }
 caption.firstElementChild.onclick=()=>go(target-1);
 caption.lastElementChild.onclick=()=>go(target+1);
 function state(){
   pause.textContent=paused?'▶':'Ⅱ';
   pause.setAttribute('aria-label',paused?'Play rotation':'Pause rotation');
   schedule();
 }
 pause.onclick=()=>{paused=!paused;state();pause.blur()};
 reduced.onchange=()=>{paused=reduced.matches;state();go(target)};
 root.onkeydown=e=>{
   if(!['ArrowLeft','ArrowRight'].includes(e.key))return;
   e.preventDefault();go(target+(e.key==='ArrowLeft'?-1:1));
 };
 deck.onpointerdown=e=>{
   if(e.button!==0||drag)return;
   cancelAnimationFrame(frame);clearTimeout(timer);
   drag={id:e.pointerId,x:e.clientX,p:pos,moved:false};
 };
 deck.onpointermove=e=>{
   if(drag?.id!==e.pointerId)return;
   const dx=e.clientX-drag.x;
   if(!drag.moved&&Math.abs(dx)<6)return;
   drag.moved=true;deck.setPointerCapture(e.pointerId);
   pos=drag.p-dx/(cards[0].offsetWidth*1.22);paint();
 };
 deck.onpointerup=deck.onpointercancel=deck.onpointerleave=e=>{
   if(drag?.id!==e.pointerId)return;
   const dx=e.clientX-drag.x;
   let to=Math.round(pos);
   if(drag.moved&&to===Math.round(drag.p)&&Math.abs(dx)>30)to+=dx<0?1:-1;
   const moved=drag.moved;drag=null;go(moved?to:target);
 };
 root.onmouseenter=()=>{hover=true;schedule()};
 root.onmouseleave=()=>{hover=false;schedule()};
 root.onfocusin=schedule;root.onfocusout=()=>requestAnimationFrame(schedule);
 document.addEventListener('visibilitychange',schedule);
 window.addEventListener('resize',paint);
 new IntersectionObserver(([e])=>{visible=e.intersectionRatio>=.4;schedule()},{threshold:[0,.4]}).observe(root);
 root.classList.add('ready');paint();state();
})();

