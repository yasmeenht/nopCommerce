(() => {
    const section = document.querySelector('.letters');
    if (!section) return;
    const rail = section.querySelector('.letter-rail');
    const cards = [...rail.children];
    const actions = section.querySelector('.letter-actions');
    const [prev, next] = actions.querySelectorAll('button');
    const counter = actions.querySelector('output');
    const wide = matchMedia('(min-width: 1001px) and (min-height: 640px) and (prefers-reduced-motion: no-preference)');
    let index = -1;
    let pending = false;
    actions.hidden = false;

    function refresh() {
        pending = false;
        const distance = section.offsetHeight - innerHeight;
        const progress = wide.matches
            ? Math.min(1, Math.max(0, -section.getBoundingClientRect().top / Math.max(1, distance))) * (cards.length - 1)
            : rail.scrollLeft / rail.clientWidth;
        if (wide.matches) rail.scrollLeft = progress * rail.clientWidth;
        const selected = Math.max(0, Math.min(cards.length - 1, Math.round(progress)));
        if (selected === index) return;
        index = selected;
        cards.forEach((card, i) => {
            card.classList.toggle('revealed', i === index);
            card.querySelector('a').tabIndex = i === index ? 0 : -1;
        });
        counter.value = (index + 1) + ' / ' + cards.length;
        prev.disabled = !index;
        next.disabled = index === cards.length - 1;
    }
    function queue() {
        if (!pending) requestAnimationFrame(refresh);
        pending = true;
    }
    function move(delta) {
        const to = Math.max(0, Math.min(cards.length - 1, index + delta));
        if (wide.matches) {
            const top = scrollY + section.getBoundingClientRect().top;
            window.scrollTo({top: top + to * (section.offsetHeight - innerHeight) / (cards.length - 1), behavior:'smooth'});
        } else rail.scrollTo({left: to * rail.clientWidth});
    }
    prev.onclick = () => move(-1);
    next.onclick = () => move(1);
    rail.onkeydown = e => {
        if (!['ArrowLeft','ArrowRight'].includes(e.key)) return;
        e.preventDefault();
        move(e.key === 'ArrowLeft' ? -1 : 1);
    };
    function setup() {
        section.classList.toggle('pinned', wide.matches);
        refresh();
    }
    wide.addEventListener('change', setup);
    window.addEventListener('scroll', queue, {passive:true});
    window.addEventListener('resize', queue);
    rail.addEventListener('scroll', () => { if (!wide.matches) queue(); }, {passive:true});
    setup();
})();
