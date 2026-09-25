(() => {
    // 1. Fallback image handling
    document.querySelectorAll('[data-home-category-image]').forEach((image) => {
        image.addEventListener('error', () => {
            const fallbackSource = image.dataset.fallbackSrc;
            if (!fallbackSource || image.src.endsWith(fallbackSource)) {
                return;
            }

            image.src = fallbackSource;
            image.classList.add('opacity-60');
        }, { once: true });
    });

    document.querySelectorAll('[data-home-category-link]').forEach((link) => {
        link.addEventListener('click', () => {
            link.setAttribute('aria-current', 'page');
        }, { once: true });
    });

    // 2. Category Carousel Navigation
    const scrollContainer = document.querySelector('[data-category-scroll]');
    if (!scrollContainer) {
        return;
    }

    const prevButtons = document.querySelectorAll('[data-category-prev], [data-category-prev-floating]');
    const nextButtons = document.querySelectorAll('[data-category-next], [data-category-next-floating]');

    const getScrollStep = () => {
        const firstCard = scrollContainer.querySelector('li');
        if (firstCard) {
            const cardWidth = firstCard.offsetWidth;
            return (cardWidth + 20) * 2;
        }
        return 340;
    };

    const updateControlsState = () => {
        const { scrollLeft, scrollWidth, clientWidth } = scrollContainer;
        const maxScroll = scrollWidth - clientWidth;
        const hasOverflow = maxScroll > 8;

        const absScroll = Math.abs(scrollLeft);
        const atStart = absScroll <= 8;
        const atEnd = absScroll >= maxScroll - 8;

        prevButtons.forEach((btn) => {
            btn.style.display = hasOverflow ? '' : 'none';
            btn.disabled = !hasOverflow || atStart;
        });

        nextButtons.forEach((btn) => {
            btn.style.display = hasOverflow ? '' : 'none';
            btn.disabled = !hasOverflow || atEnd;
        });
    };

    const scrollCarousel = (direction) => {
        const step = getScrollStep();
        // In modern RTL layouts:
        // direction > 0: forward (leftwards) -> scroll left with -step
        // direction < 0: backward (rightwards) -> scroll right with +step
        scrollContainer.scrollBy({
            left: -direction * step,
            behavior: 'smooth'
        });
    };

    nextButtons.forEach((btn) => {
        btn.addEventListener('click', () => scrollCarousel(1));
    });

    prevButtons.forEach((btn) => {
        btn.addEventListener('click', () => scrollCarousel(-1));
    });

    scrollContainer.addEventListener('scroll', updateControlsState, { passive: true });
    window.addEventListener('resize', updateControlsState, { passive: true });

    // Initial check
    setTimeout(updateControlsState, 150);

    // Mouse Drag to Scroll for Desktop
    let isDown = false;
    let startX = 0;
    let scrollStart = 0;
    let hasDragged = false;

    scrollContainer.addEventListener('mousedown', (e) => {
        // Only trigger on primary button
        if (e.button !== 0) return;
        isDown = true;
        startX = e.pageX - scrollContainer.offsetLeft;
        scrollStart = scrollContainer.scrollLeft;
        hasDragged = false;
        scrollContainer.style.cursor = 'grabbing';
    });

    window.addEventListener('mouseup', () => {
        if (!isDown) return;
        isDown = false;
        scrollContainer.style.cursor = '';
        setTimeout(() => {
            hasDragged = false;
        }, 50);
    });

    window.addEventListener('mousemove', (e) => {
        if (!isDown) return;
        const x = e.pageX - scrollContainer.offsetLeft;
        const walk = x - startX;
        if (Math.abs(walk) > 5) {
            hasDragged = true;
        }
        scrollContainer.scrollLeft = scrollStart - walk;
    });

    // Prevent clicking links when dragging
    scrollContainer.querySelectorAll('a').forEach((a) => {
        a.addEventListener('click', (e) => {
            if (hasDragged) {
                e.preventDefault();
                e.stopPropagation();
            }
        });
    });
})();
