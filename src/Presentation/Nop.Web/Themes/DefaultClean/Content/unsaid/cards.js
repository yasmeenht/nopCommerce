// UNSAID product cards: quantity stepper, add to cart / wishlist without leaving the page, and a small toast.
(() => {
    const toast = (text, ok = true, link) => {
        let box = document.querySelector('.u-toast');
        if (!box) {
            box = document.createElement('div');
            box.className = 'u-toast';
            box.setAttribute('role', 'status');
            box.setAttribute('aria-live', 'polite');
            document.body.append(box);
        }
        box.classList.toggle('is-error', !ok);
        box.innerHTML = '';
        const msg = document.createElement('span');
        msg.textContent = text;
        box.append(msg);
        if (link) {
            const a = document.createElement('a');
            a.href = link.href; a.textContent = link.text;
            box.append(a);
        }
        box.classList.add('is-on');
        clearTimeout(box._t);
        box._t = setTimeout(() => box.classList.remove('is-on'), 3200);
    };
    window.unsaidToast = toast;

    document.addEventListener('click', e => {
        const step = e.target.closest('.u-qty [data-step]');
        if (step) {
            const input = step.parentElement.querySelector('input');
            input.value = Math.min(99, Math.max(1, (parseInt(input.value, 10) || 1) + Number(step.dataset.step)));
            return;
        }
        const btn = e.target.closest('[data-u-add]');
        if (!btn || btn.disabled) return;
        e.preventDefault();
        const card = btn.closest('[data-productid]');
        const id = card.dataset.productid;
        const wish = btn.classList.contains('add-to-wishlist-button');
        const qty = wish ? 1 : (parseInt(card.querySelector('.u-qty input')?.value, 10) || 1);
        const data = {};
        if (typeof addAntiForgeryToken === 'function') addAntiForgeryToken(data);
        data[`addtocart_${id}.EnteredQuantity`] = qty;
        btn.disabled = true;
        btn.classList.add('is-busy');
        const ar = document.documentElement.lang === 'ar';
        window.jQuery.ajax({ url: btn.dataset.uAdd, type: 'POST', data, cache: false })
            .done(r => {
                if (r.redirect) { location.href = r.redirect; return; }
                if (r.updatetopcartsectionhtml) window.jQuery(AjaxCart.topcartselector || '.header-links .cart-qty').html(r.updatetopcartsectionhtml);
                if (r.updatetopwishlistsectionhtml) window.jQuery(AjaxCart.topwishlistselector || '.header-links .wishlist-qty').html(r.updatetopwishlistsectionhtml);
                if (r.updateflyoutcartsectionhtml) window.jQuery(AjaxCart.flyoutcartselector || '#flyout-cart').replaceWith(r.updateflyoutcartsectionhtml);
                if (r.success) {
                    if (wish) btn.classList.add('is-added');
                    const name = card.querySelector('.product-title a')?.textContent.trim() || '';
                    toast(wish ? (ar ? `أُضيفت ${name} إلى المفضلة ♡` : `${name} added to your wishlist ♡`)
                               : (ar ? `أُضيف ${qty} × ${name} إلى السلة` : `${qty} × ${name} added to your cart`),
                          true, wish ? { href: '/wishlist', text: ar ? 'عرض' : 'View' } : { href: '/cart', text: ar ? 'السلة' : 'View cart' });
                } else {
                    const m = Array.isArray(r.message) ? r.message.join(' ') : (r.message || '');
                    toast(m.replace(/<[^>]+>/g, '') || (ar ? 'تعذّرت الإضافة' : 'Could not add this item'), false);
                }
            })
            .fail(() => toast(ar ? 'حدث خطأ، حاول مجددًا' : 'Something went wrong. Please try again.', false))
            .always(() => { btn.disabled = false; btn.classList.remove('is-busy'); });
    });

    // Show nopCommerce's own notifications (add to cart from product page, reviews, errors…) as the same toast.
    const strip = html => { const d = document.createElement('div'); d.innerHTML = html; return d; };
    const hook = () => {
        window.displayBarNotification = (message, type) => {
            const list = typeof message === 'string' ? [message] : (message || []);
            if (!list.length) return;
            const d = strip(list.join(' '));
            const a = d.querySelector('a');
            toast(d.textContent.trim(), type !== 'error', a ? { href: a.href, text: a.textContent.trim() } : null);
        };
    };
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', hook); else hook();
})();
// Product page: size pills, quantity stepper.
(() => {
    const page = document.querySelector('.product-details-page');
    if (!page) return;
    page.querySelectorAll('.attributes dt').forEach(dt => {
        const t = dt.textContent.trim();
        if (t !== 'Choose a size' && t !== 'اختر الحجم') return;
        const dd = dt.nextElementSibling;
        dt.classList.add('u-size-label'); dd.classList.add('u-size');
        dd.querySelectorAll('li label').forEach(l => {
            const m = l.textContent.trim().match(/^(.*?)\s*\[(.+)\]$/);
            const name = m ? m[1] : l.textContent.trim();
            l.innerHTML = '';
            const b = document.createElement('b'); b.textContent = name; l.append(b);
            const s = document.createElement('small'); s.textContent = m ? m[2] : (document.documentElement.lang === 'ar' ? 'السعر الأساسي' : 'Base price'); l.append(s);
        });
        const block = dt.closest('.attributes');
        const wrap = document.createElement('div');
        wrap.className = 'attributes u-size-block';
        const dl = document.createElement('dl');
        dl.append(dt, dd); wrap.append(dl);
        block.before(wrap);
    });
    page.querySelectorAll('.add-to-cart-panel .qty-input').forEach(input => {
        if (input.type === 'hidden' || input.closest('.u-qty')) return;
        const box = document.createElement('div'); box.className = 'u-qty u-qty-lg';
        const mk = (s, txt) => { const b = document.createElement('button'); b.type = 'button'; b.dataset.step = s; b.textContent = txt; b.setAttribute('aria-label', txt); return b; };
        input.before(box); box.append(mk(-1, '−'), input, mk(1, '+'));
        box.addEventListener('click', () => input.dispatchEvent(new Event('change', { bubbles: true })));
    });
})();
// Cart: keep scroll position after updates, two stages (bag → finishing touches), friendlier edit links.
(() => {
    const form = document.getElementById('shopping-cart-form');
    if (!form || !document.querySelector('.shopping-cart-page')) return;
    const ar = document.documentElement.lang === 'ar';
    const key = 'unsaid-cart-pos';
    try {
        const saved = JSON.parse(sessionStorage.getItem(key) || 'null');
        sessionStorage.removeItem(key);
        if (saved && saved.path === location.pathname) {
            if (saved.stage === 'extras') document.body.classList.add('u-stage-extras');
            requestAnimationFrame(() => window.scrollTo(0, saved.y));
        }
    } catch { }
    form.addEventListener('submit', () => {
        sessionStorage.setItem(key, JSON.stringify({ path: location.pathname, y: window.scrollY, stage: document.body.classList.contains('u-stage-extras') ? 'extras' : 'bag' }));
    });
    // hide leftover test checkout attribute(s)
    form.querySelectorAll('.checkout-attributes dt').forEach(dt => {
        if (/^test\d*$/i.test(dt.textContent.replace(/[*:]/g, '').trim())) { dt.nextElementSibling?.remove(); dt.remove(); }
    });
    form.querySelectorAll('.edit-item a').forEach(a => {
        a.textContent = ar ? '✎ تعديل الحجم أو إضافة ملاحظة' : '✎ Edit size or add a note';
    });
    const checkout = document.getElementById('checkout');
    if (!checkout) return;
    // Build the stage header + "back" link
    const head = document.createElement('div');
    head.className = 'u-stages';
    head.innerHTML = `<button type="button" data-stage="bag"><b>1</b>${ar ? 'السلة' : 'Your bag'}</button><span></span><button type="button" data-stage="extras"><b>2</b>${ar ? 'اللمسات الأخيرة' : 'Finishing touches'}</button><span></span><span class="u-stage-next"><b>3</b>${ar ? 'الدفع' : 'Checkout'}</span>`;
    const title = document.querySelector('.shopping-cart-page .page-title');
    (title || form).after(head);
    const label = checkout.textContent;
    const sync = () => {
        const extras = document.body.classList.contains('u-stage-extras');
        checkout.textContent = extras ? label : (ar ? 'متابعة' : 'Continue');
        head.querySelectorAll('[data-stage]').forEach(b => b.classList.toggle('is-on', (b.dataset.stage === 'extras') === extras));
    };
    const go = stage => { document.body.classList.toggle('u-stage-extras', stage === 'extras'); sync(); window.scrollTo({ top: 0, behavior: 'smooth' }); };
    head.addEventListener('click', e => { const b = e.target.closest('[data-stage]'); if (b) go(b.dataset.stage); });
    document.addEventListener('click', e => {
        if (e.target.closest('#checkout') && !document.body.classList.contains('u-stage-extras')) {
            e.preventDefault(); e.stopImmediatePropagation(); go('extras');
        }
    }, true);
    sync();
})();
// One-page checkout as stages: only the current step shows, with a progress bar on top.
(() => {
    const opc = document.getElementById('checkout-steps');
    if (!opc) return;
    const steps = [...opc.querySelectorAll(':scope > li.tab-section')];
    const bar = document.createElement('ol');
    bar.className = 'u-checkout-bar';
    steps.forEach((li, i) => {
        const t = li.querySelector('.step-title .title')?.textContent.trim() || '';
        const item = document.createElement('li');
        item.innerHTML = `<b>${i + 1}</b><span></span>`;
        item.querySelector('span').textContent = t;
        bar.append(item);
    });
    opc.before(bar);
    const sync = () => {
        const active = steps.findIndex(li => li.classList.contains('active'));
        [...bar.children].forEach((b, i) => {
            b.classList.toggle('is-on', i === active);
            b.classList.toggle('is-done', active > -1 && i < active);
        });
        if (active > -1) document.documentElement.style.setProperty('--u-step', active);
    };
    const mo = new MutationObserver(() => { sync(); });
    steps.forEach(li => mo.observe(li, { attributes: true, attributeFilter: ['class'] }));
    let last = -1;
    new MutationObserver(() => {
        const a = steps.findIndex(li => li.classList.contains('active'));
        if (a !== last) { last = a; window.scrollTo({ top: Math.max(0, bar.getBoundingClientRect().top + scrollY - 120), behavior: 'smooth' }); }
    }).observe(opc, { attributes: true, subtree: true, attributeFilter: ['class'] });
    sync();
})();
;(() => {
  const clearSheet = () => document.getElementById('unsaid-print-sheet')?.remove();
  window.addEventListener('beforeprint', () => {
    clearSheet();
    const receipt = document.querySelector('#opc-confirm_order.active .receipt-paper, .shopping-cart-page .receipt-paper');
    if (!receipt) return;
    const sheet = document.createElement('div');
    sheet.id = 'unsaid-print-sheet';
    sheet.className = 'cart-footer';
    const copy = receipt.cloneNode(true);
    copy.querySelectorAll('button,input,script,.terms-of-service,.checkout-buttons,.addon-buttons,.receipt-print,.receipt-printer').forEach(el => el.remove());
    copy.querySelectorAll('[id]').forEach(el => el.removeAttribute('id'));
    sheet.append(copy);
    document.body.append(sheet);
  });
  window.addEventListener('afterprint', clearSheet);
})();

