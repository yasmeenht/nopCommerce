(() => {
    const rail = document.querySelector('#atelier .chapters');
    const slides = Array.from(rail.children);
    const buttons = document.querySelectorAll('#atelier button');
    buttons.forEach((button, index) => {
        button.onclick = () => slides[index].scrollIntoView({block:'nearest', inline:'start'});
    });
    const observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
            const active = entry.intersectionRatio >= .5;
            entry.target.classList.toggle('active', active);
            if (active) buttons.forEach((button, i) => button.disabled = slides[i] === entry.target);
        }
    }, {threshold: .5});
    slides.forEach(slide => observer.observe(slide));
})();
