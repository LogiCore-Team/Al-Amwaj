/**
 * Al-Amwaj Fishing Store — Homepage Client Controller
 * Strict Separation of Concerns (Zero inline JavaScript in Razor)
 * Pure Vanilla JS - Zero dependencies.
 */
(() => {
    'use strict';

    // 1. Fallback Image Handling for Categories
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

    // 2. Active Category Link State
    document.querySelectorAll('[data-home-category-link]').forEach((link) => {
        link.addEventListener('click', () => {
            link.setAttribute('aria-current', 'page');
        }, { once: true });
    });

    // 3. Interactive Category Carousel Controls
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
            return (cardWidth + 16) * 2;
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
        btn.addEventListener('click', (e) => {
            e.preventDefault();
            scrollCarousel(1);
        });
    });

    prevButtons.forEach((btn) => {
        btn.addEventListener('click', (e) => {
            e.preventDefault();
            scrollCarousel(-1);
        });
    });

    scrollContainer.addEventListener('scroll', updateControlsState, { passive: true });
    window.addEventListener('resize', updateControlsState, { passive: true });

    // Initial check
    setTimeout(updateControlsState, 150);

    // 4. Desktop Mouse Drag-and-Snap
    let isDown = false;
    let startX = 0;
    let scrollStart = 0;
    let hasDragged = false;

    scrollContainer.addEventListener('mousedown', (e) => {
        if (e.button !== 0) return;
        isDown = true;
        startX = e.pageX - scrollContainer.offsetLeft;
        scrollStart = scrollContainer.scrollLeft;
        hasDragged = false;
        scrollContainer.classList.add('cursor-grabbing');
    });

    window.addEventListener('mouseup', () => {
        if (!isDown) return;
        isDown = false;
        scrollContainer.classList.remove('cursor-grabbing');
        setTimeout(() => {
            hasDragged = false;
        }, 50);
    });

    window.addEventListener('mousemove', (e) => {
        if (!isDown) return;
        const x = e.pageX - scrollContainer.offsetLeft;
        const walk = x - startX;
        if (Math.abs(walk) > 6) {
            hasDragged = true;
        }
        scrollContainer.scrollLeft = scrollStart - walk;
    });

    // Prevent accidental link opening while dragging
    scrollContainer.querySelectorAll('a').forEach((a) => {
        a.addEventListener('click', (e) => {
            if (hasDragged) {
                e.preventDefault();
                e.stopPropagation();
            }
        });
    });

    // 5. Accessible Keyboard Navigation (Arrow Keys)
    scrollContainer.setAttribute('tabindex', '0');
    scrollContainer.addEventListener('keydown', (e) => {
        if (e.key === 'ArrowLeft') {
            e.preventDefault();
            scrollCarousel(1);
        } else if (e.key === 'ArrowRight') {
            e.preventDefault();
            scrollCarousel(-1);
        }
    });
})();
