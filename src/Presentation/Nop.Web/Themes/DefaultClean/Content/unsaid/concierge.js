// Enhance both new recommendations and conversations restored by the assistant.
(() => {
 const log=document.querySelector('#ua-log');
 if(!log)return;
 const ar=document.querySelector('#ua-root').dir==='rtl';
 const t=(en,arabic)=>ar?arabic:en;
 const base=new URL('../../../../',document.currentScript.src).pathname;
 const el=(tag,cls,text)=>{
   const node=document.createElement(tag);node.className=cls;node.textContent=text||'';
   if(tag==='button')node.type='button';
   return node;
 };
 function prompt(text){
   const input=document.querySelector('#ua-in');
   if(input.value.trim()||document.querySelector('#ua-send').disabled)return;
   input.value=text;document.querySelector('#ua-form').requestSubmit();
 }
 function suggestions(row,items){
   for(const text of items){
     if(row.textContent.toLowerCase().includes(text.toLowerCase()))continue;
     const button=el('button','ua-chip',text);
     button.onclick=()=>prompt(text);row.append(button);
   }
 }
 function updateCounters(result){
   for(const key of ['cart','wishlist']){
     const value=result['updatetop'+key+'sectionhtml'];
     if(!value)continue;
     const count=value.replace(/[^0-9٠-٩]/g,'');
     document.querySelectorAll('.'+key+'-qty').forEach(b=>{b.textContent=value;b.dataset.count=count});
     if(key==='cart')document.querySelectorAll('.story-cart').forEach(a=>a.textContent='Cart ('+count+')');
   }
   if(result.updateflyoutcartsectionhtml&&window.jQuery)window.jQuery('#flyout-cart').replaceWith(result.updateflyoutcartsectionhtml);
 }
 const pending=new Set(), handlers=new WeakMap();
 function enhance(a){
   const url=new URL(a.href,location.href);
   if(url.origin!==location.origin)return;
   const wrap=el('article','ua-pick'),actions=el('div','ua-actions');
   const img=a.querySelector('.ua-img');
   const original=img.style.backgroundImage.match(/\/(\d{7})_/);
   if(original&&+original[1]>=141&&+original[1]<=200)
     img.style.backgroundImage='url("'+base+'Themes/DefaultClean/Content/unsaid/hearts/'+Number(original[1])+'.png")';
   const name=a.querySelector('.ua-cn').textContent;
   const cart=el('button','ua-add',t('Add to cart','أضف للسلة'));
   const wish=el('button','ua-save','♡');
   wish.title=t('Add to wishlist','أضف للمفضلة');wish.setAttribute('aria-label',wish.title+' '+name);
   const edit=el('button','ua-edit',t('+ Size, note or qty','+ حجم أو رسالة أو كمية'));
   const fields=el('div','ua-fields');fields.hidden=true;
   const status=el('div','ua-status');status.setAttribute('role','status');
   a.replaceWith(wrap);actions.append(cart,wish);wrap.append(a,actions,edit,fields,status);
   let details;
   // Read the live form so every product uses its own attribute IDs and allowed actions.
   async function load(){
     if(details)return details;
     const res=await fetch(url,{mode:'same-origin'});
     if(!res.ok)throw Error();
     const page=new DOMParser().parseFromString(await res.text(),'text/html');
     const form=page.querySelector('#product-details-form');
     const qty=form?.querySelector('[name$=".EnteredQuantity"]');
     if(!qty)throw Error();
     const group=document.createDocumentFragment();
     const field=(key,title,type,limit)=>{
       const label=el('label','',title);
       const control=el(type==='textarea'?'textarea':'input','');
       control.name=key;control.dir='auto';
       if(type==='number'){control.type='number';control.min=1;control.value=qty.value||1;control.required=true}
       else {if(type==='text')control.type='text';control.maxLength=limit;}
       label.append(control);group.append(label);
     };
     field(qty.name,t('Quantity','الكمية'),'number');
     for(const item of form.querySelectorAll('[name^="product_attribute_"]')){
       if(item.type==='radio'){
         let select=group.querySelector('select[name="'+CSS.escape(item.name)+'"]');
         if(!select){
           const label=el('label','',t('Size','الحجم'));
           select=el('select','');select.name=item.name;select.required=true;
           select.add(new Option(t('Choose size','اختار الحجم'),''));
           label.append(select);group.append(label);
         }
         select.add(new Option(item.labels[0]?.textContent.trim()||item.value,item.value,item.checked,item.checked));
       }
       else if(item.type==='text')field(item.name,t('Cake lettering · 24','على الكيكة · ٢٤'),'text',24);
       else if(item.type==='textarea')field(item.name,t('Gift note · 200','بطاقة هدية · ٢٠٠'),'textarea',200);
       else throw Error();
     }
     fields.replaceChildren(group);
     details=form;return form;
   }
   function reveal(){
     requestAnimationFrame(()=>{
       const rect=wrap.getBoundingClientRect(),area=log.getBoundingClientRect();
       const bottom=rect.bottom-area.bottom+15;
       if(bottom>0)log.scrollTop+=bottom;
       else if(rect.top<area.top)log.scrollTop+=rect.top-area.top-12;
     });
   }
   async function run(kind,quantity){
     if(pending.has(url.href))return;
     pending.add(url.href);cart.disabled=wish.disabled=edit.disabled=true;
     status.textContent=t('One moment…','لحظة…');
     try{
       const form=await load();
       status.replaceChildren();
       if(kind==='edit'){
         fields.hidden=!fields.hidden;
         edit.textContent=fields.hidden?t('+ Size, note or qty','+ حجم أو رسالة أو كمية'):t('Done editing','تم');
         edit.setAttribute('aria-expanded',String(!fields.hidden));return;
       }
       if(quantity!=null)fields.querySelector('input[type=number]').value=quantity;
       const button=form.querySelector('.add-to-'+kind+'-button');
       if(!button||button.disabled)throw Error();
       const id=Number(button.dataset.productid);
       if(!Number.isSafeInteger(id)||id<=0)throw Error();
       const data=new FormData();
       const token=document.querySelector('input[name="__RequestVerificationToken"]');
       if(token)data.set(token.name,token.value);
       for(const control of fields.querySelectorAll('input,textarea,select')){
         if(!control.checkValidity()){fields.hidden=false;control.reportValidity();return}
         data.set(control.name,control.value);
       }
       const isCart=kind==='cart';
       const res=await fetch(base+'addproducttocart/details/'+id+'/'+(isCart?1:2),{method:'POST',body:data,mode:'same-origin'});
       if(!res.ok)throw Error();
       const result=await res.json();
       if(!result.success){
         if(result.message){status.textContent=[result.message].flat().join(' ');return}
         throw Error();
       }
       const confirmed=Number(fields.querySelector('input[type=number]').value);
       updateCounters(result);
       if(!isCart)wish.textContent='♥';
       const link=el('a','',isCart?t('View cart →','عرض السلة'):t('View wishlist →','عرض المفضلة'));
       link.href=base+kind;
       status.append(isCart?t('Added ✓ ','تمت الإضافة ✓ '):t('Saved ✓ ','تم الحفظ ✓ '),link);
       fields.hidden=true;edit.setAttribute('aria-expanded','false');
       edit.textContent=t('+ Size, note or qty','+ حجم أو رسالة أو كمية');
       fields.querySelector('input[type=number]').value=1;
       fields.querySelectorAll('textarea,input[type=text]').forEach(field=>field.value='');
       const row=log.querySelector('.ua-chips:last-child');
       if(row&&!row.dataset.pair){row.dataset.pair='1';suggestions(row,[t('What pairs with '+name+'?', 'شو بناسب '+name+'؟')])}
       return confirmed;
     }catch{
       status.textContent=t('Couldn’t confirm. Check the product or your list.','تعذر التأكيد. تحقق من المنتج أو القائمة.');
     }finally{
       pending.delete(url.href);cart.disabled=wish.disabled=edit.disabled=false;reveal();
     }
   }
   handlers.set(wrap,{name,run});
   cart.onclick=()=>run('cart');wish.onclick=()=>run('wishlist');edit.onclick=()=>run('edit');
 }
// Only explicit shopper submissions can run actions. Never execute model text or restored history.
 const input=document.querySelector('#ua-in'),send=document.querySelector('#ua-send');
 const normalize=s=>s.toLowerCase().replace(/[٠-٩]/g,d=>String(d.charCodeAt(0)-1632))
   .replace(/[“”"'’]/g,'').replace(/[(),.!?،؟:]/g,' ').replace(/\s+/g,' ').trim();
 function plan(text,products){
   let s=normalize(text).replace(/^(?:can you |could you |please |ممكن )+/,'');
   if(!/^(?:add\b|put\b|save\b|wishlist\b|أضف|اضف|ضيف|حط|احفظ)/.test(s)){
     if(/\b(?:cart|wishlist|basket)\b|السلة|المفضلة/.test(s)&&/\b(?:add|save|put)\b|ضيف|اضف|أضف/.test(s))return {};
     return null;
   }
   if(/\b(?:note|message|lettering|icing|write)\b/.test(s))return {};
   const wishlist=/\b(?:wish ?list|save|favorites?)\b|مفضل|احفظ/.test(s);
   if(wishlist&&/\b(?:cart|basket|bag)\b|سلة/.test(s))return {};
   const kind=wishlist?'wishlist':'cart';
   const multi=/\b(?:both|all|them)\b|الاثنين|التنتين|كلهم|ضيفهم/.test(s);
   if((/\bboth\b|الاثنين|التنتين/.test(s)&&products.length!==2)||!products.length)return {};
   const named=[];
   products.forEach((p,i)=>{
     const key=normalize(p.name);
     if(key&&s.includes(key)){s=s.replace(key,' item'+i+' ');named.push(i)}
   });
   if(/\b(?:first|second|third|fourth|last)\b/.test(s)){
     const index={first:0,second:1,third:2,fourth:3,last:products.length-1};
     s=s.replace(/\b(first|second|third|fourth|last)\b/g,(_,word)=>{named.push(index[word]);return 'item'+index[word]});
   }
   if(named.some(i=>!products[i])||(!multi&&!named.length&&products.length!==1))return {};
   const selected=multi?products.map((_,i)=>i):named.length?[...new Set(named)]:[0];
   const counts=new Map();
   s=s.replace(/\b(two|three|four|five)\b/g,w=>({two:2,three:3,four:4,five:5})[w])
     .replace(/\b(?:and i want|to be|pieces?|pcs|of|the|cakes?|copies|please|quantity|qty)\b/g,' ')
     .replace(/قطع|حبات/g,' ').replace(/\s+/g,' ').trim();
   const nums=s.match(/\b\d+\b/g)||[];
   if(nums.some(x=>Number(x)<1||Number(x)>99)||/\d[.,]\d/.test(text))return {};
   if(nums.length){
     if(selected.length===1&&nums.length===1)counts.set(selected[0],Number(nums[0]));
     else if(/\beach\b/.test(s)&&nums.length===1)selected.forEach(i=>counts.set(i,Number(nums[0])));
     else {
       let used=0;
       s.replace(/\b(?:item(\d+) (?:x ?)?(\d+)|(\d+) (?:x )?item(\d+))\b/g,(_,a,b,c,d)=>{
         counts.set(Number(a??d),Number(b??c));used++;
       });
       if(used!==nums.length||counts.size!==used)return {};
     }
   }
   // Reject unrecognized qualifiers, exclusions and names instead of guessing.
   const rest=s.replace(/\b(?:item\d+|\d+|add|put|save|wish|wishlist|list|favorites?|in|into|to|my|cart|bag|basket|it|this|that|one|both|all|them|and|each|x|these|those|products?|items?)\b/g,'')
     .replace(/ضيفهم|ضيفها|ضيفه|أضف|اضف|ضيف|حطها|حطه|حط|احفظ|الاثنين|التنتين|كلهم|للسلة|للسله|للمفضلة|على|السلة|المفضلة|هاد|هاي/g,'').trim();
   if(rest)return {};
   return {kind,items:selected.map(i=>({product:products[i],quantity:counts.get(i)}))};
 }
 function row(text,who){
   const line=el('div','ua-row '+who),msg=el('div','ua-b',text);
   msg.dir='auto';line.append(msg);log.append(line);log.scrollTop=log.scrollHeight;return msg;
 }
 let ordering=false;
 async function command(e){
   if(e.type==='keydown'&&(e.key!=='Enter'||e.shiftKey||e.isComposing))return;
   if(ordering){e.preventDefault();e.stopImmediatePropagation();return}
   if(send.disabled)return;
   const text=input.value.trim();
   const latest=[...log.querySelectorAll('.ua-cards')].pop();
   const products=latest?[...latest.querySelectorAll('.ua-pick')].map(p=>handlers.get(p)).filter(Boolean):[];
   const action=plan(text,products);
   if(!action)return;
   e.preventDefault();e.stopImmediatePropagation();
   input.value='';input.dispatchEvent(new Event('input'));
   row(text,'me');
   if(!action.items){
     row(t('Nothing was added. Choose a product above, or type its exact name and quantity. Use “Size, note or qty” for custom text.','ما أضفت إشي. اختار المنتج من فوق أو اكتب اسمه والكمية. للكتابة استخدم خيار الرسالة.'),'bot');
     return;
   }
   ordering=true;send.disabled=true;input.readOnly=true;
   const reply=row(t('Checking with the store…','لحظة، عم بتأكد…'),'bot');
   try{
     const lines=[];
     for(const {product,quantity} of action.items){
       const qty=await product.run(action.kind,quantity);
       lines.push(qty?'✓ '+qty+' × '+product.name:t('Couldn’t confirm: ','تعذر التأكيد: ')+product.name);
     }
     const cart=action.kind==='cart';
     reply.textContent=(cart?t('Cart','السلة'):t('Wishlist','المفضلة'))+'\n'+lines.join('\n')+'\n';
     const link=el('a','',cart?t('View cart →','عرض السلة'):t('View wishlist →','عرض المفضلة'));
     link.href=base+action.kind;link.style.textDecoration='underline';reply.append(link);
   }finally{
     ordering=false;send.disabled=false;input.readOnly=false;
     requestAnimationFrame(()=>log.scrollTop=log.scrollHeight);
   }
 }
 document.querySelector('#ua-form').addEventListener('submit',command,true);
 input.addEventListener('keydown',command,true);


 function added(node){
   if(node.classList?.contains('ua-cards')){
     node.querySelectorAll('a.ua-card').forEach(enhance);
     requestAnimationFrame(()=>log.scrollTop=log.scrollHeight);
   }
   if(node.classList?.contains('ua-chips')){
     if(!log.querySelector('.ua-cards'))suggestions(node,[t('Show me heart cakes','فرجيني كيك القلوب'),t('Gift boxes','بوكسات هدايا'),t('Cheesecakes','تشيزكيك')]);
     else suggestions(node,[t('Something cheaper?','في إشي أرخص؟'),t('Show me other options','خيارات ثانية')]);
   }
 }
 [...log.children].forEach(added);
 new MutationObserver(records=>records.forEach(r=>r.addedNodes.forEach(added))).observe(log,{childList:true});
})();





