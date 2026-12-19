(() => {
    const panel = document.querySelector('#refine');
    if (panel) {
        const low = panel.querySelector('#range-low');
        const high = panel.querySelector('#range-high');
        const apply = panel.querySelector('[data-show-results]');
        const range = () => [Number(low.value || low.min), Number(high.value || high.max)];
        let committed = low ? range() : null;
        if (low) {
            // Commit edits only on View products. Paging and sorting reuse the current range.
            window.jQuery(CatalogProducts).on('before', e => {
                if (committed[0] !== Number(low.min) || committed[1] !== Number(high.max))
                    e.payload.urlBuilder.addParameter('price', committed.join('-'));
            });
            panel.addEventListener('input', () => high.setCustomValidity(''));
            panel.addEventListener('keydown', e => {
                if (e.key === 'Enter' && (e.target === low || e.target === high)) {
                    e.preventDefault();
                    apply.click();
                }
            });
            panel.addEventListener('close', () => {
                low.value = committed[0] === Number(low.min) ? '' : committed[0];
                high.value = committed[1] === Number(high.max) ? '' : committed[1];
                high.setCustomValidity('');
            });
        }
        apply.onclick = () => {
            if (low) {
                const next = range();
                high.setCustomValidity(next[0] > next[1] ? (document.documentElement.lang === 'ar' ? 'تحقق من نطاق السعر' : 'Maximum must be at least the minimum.') : '');
                if (!low.reportValidity() || !high.reportValidity()) return;
                if (next.join() !== committed.join()) {
                    committed = next;
                    CatalogProducts.getProducts();
                }
            }
            panel.close();
        };
        const open = document.querySelector('.open-refine');
        open.addEventListener('click', () => panel.showModal());
        panel.addEventListener('click', event => {
            if (event.target === panel || event.target.closest('[data-dismiss]')) panel.close();
        });
    }

    document.querySelectorAll('.product-details-page .attributes dt').forEach(dt => {
        const label = dt.querySelector('label');
        const field = dt.nextElementSibling?.querySelector('input[type=text],textarea');
        if (!field || !label || !['Cake lettering','Gift message'].includes(label.textContent.trim())) return;
        const icing = field.tagName === 'INPUT';
        const block = dt.closest('.attributes');
        if (!block.classList.contains('personal-note')) {
            block.classList.add('personal-note');
            const title=document.createElement('h3');
            title.textContent='Make it personal ♡';
            block.prepend(title);
        }
        label.htmlFor=field.id;
        label.textContent=icing?'Words on the cake · optional':'Gift note on a card · optional';
        field.maxLength=icing?24:200;
        field.dir='auto';
        field.placeholder=icing?'Happy birthday, Lina!':'A little something to brighten your day…';
        const counter=document.createElement('small');
        counter.id=field.id+'-count';
        field.setAttribute('aria-describedby',counter.id);
        field.after(counter);
        const update=()=>counter.textContent=field.value.length+' / '+field.maxLength;
        field.addEventListener('input',update);
        update();
    });
    // Animate only a redemption that the server has confirmed.
    const ticket = document.querySelector('.ticket');
    if (!ticket) return;
    if (ticket.querySelector('.message-failure,.message-success')) {
        ticket.scrollIntoView({block:'center'});
    }
    if (ticket.dataset.accepted !== 'yes' || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
    const target = ticket.querySelector('.current-code') || ticket.querySelector('.message-success');
    if (!target) return;
    const source = ticket.querySelector('.coupon-code').getBoundingClientRect();
    const destination = target.getBoundingClientRect();
    const canvas = document.createElement('canvas');
    canvas.setAttribute('aria-hidden','true');
    const rect = ticket.getBoundingClientRect();
    canvas.width = rect.width * 2;
    canvas.height = rect.height * 2;
    canvas.style.cssText='position:absolute;inset:0;width:100%;height:100%;pointer-events:none';
    ticket.append(canvas);
    const ctx = canvas.getContext('2d');
    ctx.scale(2,2);
    const dust = Array.from({length:320}, (_,i) => ({
        x:source.left-rect.left+Math.random()*source.width,
        y:source.top-rect.top+Math.random()*source.height,
        tx:destination.left-rect.left+Math.random()*destination.width,
        ty:destination.top-rect.top+Math.random()*destination.height,
        lift:20+Math.random()*65, delay:Math.random()*300,
        size:1+Math.random()*2, color:['#661d32','#b57052','#e39776','#fffaf0'][i%4]
    }));
    const start = performance.now();
    function frame(now) {
        ctx.clearRect(0,0,canvas.width,canvas.height);
        for(const d of dust) {
            const t=(now-start-d.delay)/820;
            if(t<=0 || t>=1) continue;
            const u=t*t*(3-2*t);
            ctx.fillStyle=d.color;
            ctx.globalAlpha=Math.sin(Math.PI*t);
            ctx.fillRect(d.x+(d.tx-d.x)*u,d.y+(d.ty-d.y)*u-d.lift*4*t*(1-t),d.size,d.size);
        }
        if(now-start<1150) requestAnimationFrame(frame);
        else canvas.remove();
    }
    requestAnimationFrame(frame);
})();

