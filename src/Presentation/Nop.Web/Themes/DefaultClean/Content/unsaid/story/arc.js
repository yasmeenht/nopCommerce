(()=>{
 const root=document.querySelector('.heart-arc');
 if(!root)return;
 const wheel=root.querySelector('.arc-wheel'),cards=[...wheel.children],n=cards.length;
 const info=root.querySelector('.arc-info'),buy=root.querySelector('.arc-buy'),photo=root.querySelector('.arc-photo');
 const reduced=matchMedia('(prefers-reduced-motion: reduce)');
 let current=0;
 function show(i){
   current=(i+n)%n;
   cards.forEach((a,j)=>{
     const d=(j-current+n+Math.floor(n/2))%n-Math.floor(n/2);
     const list=root.classList.contains('arc-list');const far=Math.abs(d)>2;
     if(far)a.style.transition='none';
     a.style.setProperty('--angle',d*(list?4:15)+'deg');
     a.style.setProperty('--light',far?0:list?(d?Math.max(.33,.83-Math.abs(d)*.2):1):(d?.73:1));
     a.style.setProperty('--scale',d?.65:1);
     a.style.setProperty('--step',d);
     a.style.setProperty('--inset',d*d);
     a.style.pointerEvents=far?'none':'auto';
     a.tabIndex=far?-1:0;
     a.setAttribute('aria-current',String(!d));
     if(far){void a.offsetWidth;a.style.removeProperty('transition')}
   });
   const a=cards[current],data=a.dataset;
   root.querySelector('.arc-count').textContent=[current+1,n].map(x=>String(x).padStart(2,'0')).join(' / ');

   info.querySelector('p').textContent=[data.cake,data.price].filter(Boolean).join('  ·  ');
   buy.href=photo.href=a.href;
   const image=photo.firstElementChild;
   image.srcset=[768,1280,2048,3840].map(w=>data.photo+'-'+w+'.webp '+w+'w').join(', ');
   image.src=data.photo+'-1280.webp';
   image.alt=data.cake;
   if(!reduced.matches){
     info.animate([{opacity:.3,transform:'translateY(8px)'},{opacity:1,transform:'none'}],{duration:320});
     photo.animate([{opacity:.65},{opacity:1}],{duration:390});
   }
 }
 root.querySelectorAll('button').forEach((b,i)=>b.onclick=()=>show(current+(i?1:-1)));
 cards.forEach((a,i)=>{a.draggable=false;a.onclick=e=>{if(current!==i){e.preventDefault();show(i)}}});
 root.onkeydown=e=>{
   if(!['ArrowLeft','ArrowRight','ArrowUp','ArrowDown'].includes(e.key))return;
   e.preventDefault();show(current+(['ArrowLeft','ArrowUp'].includes(e.key)?-1:1));
   if(wheel.contains(e.target))cards[current].focus({preventScroll:true});
 };
 for(const el of [wheel,photo]){
   let start=null,block=false;
   el.draggable=false;
   const axis=el===wheel?'clientY':'clientX';
   el.onpointerdown=e=>{start=e[axis];block=false};
   el.onpointercancel=()=>start=null;
   el.onpointerup=e=>{
     if(start===null)return;
     const delta=e[axis]-start;start=null;
     if(Math.abs(delta)>30){block=true;show(current+(delta<0?1:-1))}
   };
   el.addEventListener('click',e=>{if(block){e.preventDefault();e.stopPropagation();block=false}},true);
 }
 if(root.classList.contains('arc-list')){let lock=0;wheel.addEventListener('wheel',e=>{if(Math.abs(e.deltaY)<8||e.ctrlKey||(current===0&&e.deltaY<0)||(current===n-1&&e.deltaY>0))return;e.preventDefault();const t=Date.now();if(t-lock<420)return;lock=t;show(current+(e.deltaY>0?1:-1))},{passive:false})}
 show(0);
})();
