/**
 * Al-Amwaj Fishing Store — Homepage Client Controller
 * Strict Separation of Concerns (Zero inline JavaScript in Razor)
 * Pure Vanilla JS - Zero dependencies.
 */
(() => {
    'use strict';

    // ==========================================================================
    // 0. Dynamic Cinematic Hero Slider (Autoplay, Touch Gestures, Pause on Hover)
    // ==========================================================================
    const initHeroSlider = () => {
        const slider = document.getElementById('hero-slider');
        if (!slider) return;

        const slides = Array.from(slider.querySelectorAll('[data-hero-slide]'));
        const indicators = Array.from(slider.querySelectorAll('[data-hero-indicator]'));
        const prevBtn = slider.querySelector('[data-hero-prev]');
        const nextBtn = slider.querySelector('[data-hero-next]');

        const totalSlides = slides.length;
        if (totalSlides <= 1) return;

        let currentIndex = 0;
        let autoplayTimer = null;
        let isPaused = false;
        let touchResumeTimer = null;
        const autoplayInterval = parseInt(slider.dataset.autoplayInterval || '6500', 10);
        const prefersReducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

        const updateSlide = (nextIndex, isManual = false) => {
            const targetIndex = (nextIndex + totalSlides) % totalSlides;
            if (targetIndex === currentIndex && !isManual) return;

            // 1. Toggle Slide Visibility & Accessibility
            slides.forEach((slide, idx) => {
                const isActive = idx === targetIndex;
                slide.classList.toggle('is-active', isActive);
                slide.setAttribute('aria-hidden', isActive ? 'false' : 'true');
            });

            // 2. Update Indicator Pills & Restart Progress Animation
            indicators.forEach((btn, idx) => {
                const isActive = idx === targetIndex;
                btn.setAttribute('aria-selected', isActive ? 'true' : 'false');
                
                const pill = btn.querySelector('.hero-indicator-pill');
                const fill = btn.querySelector('.hero-indicator-fill');

                if (pill) {
                    if (isActive) {
                        pill.classList.remove('w-2', 'sm:w-2.5', 'bg-white/40');
                        pill.classList.add('w-6', 'sm:w-8', 'bg-white/30');
                    } else {
                        pill.classList.remove('w-6', 'sm:w-8', 'bg-white/30');
                        pill.classList.add('w-2', 'sm:w-2.5', 'bg-white/40');
                    }
                }

                if (fill) {
                    if (isActive) {
                        fill.classList.remove('hidden');
                        // Reflow to restart keyframe animation from 0%
                        fill.style.animation = 'none';
                        void fill.offsetWidth;
                        fill.style.animation = '';
                    } else {
                        fill.classList.add('hidden');
                        fill.style.animation = 'none';
                    }
                }
            });

            currentIndex = targetIndex;

            if (isManual) {
                restartAutoplay();
            }
        };

        const nextSlide = (isManual = false) => updateSlide(currentIndex + 1, isManual);
        const prevSlide = (isManual = false) => updateSlide(currentIndex - 1, isManual);

        const pauseAutoplay = () => {
            isPaused = true;
            slider.classList.add('is-paused');
        };

        const resumeAutoplay = () => {
            isPaused = false;
            slider.classList.remove('is-paused');
        };

        const stopAutoplay = () => {
            if (autoplayTimer) {
                clearInterval(autoplayTimer);
                autoplayTimer = null;
            }
        };

        const startAutoplay = () => {
            stopAutoplay();
            if (prefersReducedMotion || totalSlides <= 1) return;
            autoplayTimer = setInterval(() => {
                if (!isPaused) {
                    nextSlide(false);
                }
            }, autoplayInterval);
        };

        const restartAutoplay = () => {
            stopAutoplay();
            startAutoplay();
        };

        // Event Listeners: Navigation Buttons
        nextBtn?.addEventListener('click', (e) => {
            e.preventDefault();
            nextSlide(true);
        });

        prevBtn?.addEventListener('click', (e) => {
            e.preventDefault();
            prevSlide(true);
        });

        // Event Listeners: Indicator Pills
        indicators.forEach((btn, idx) => {
            btn.addEventListener('click', (e) => {
                e.preventDefault();
                updateSlide(idx, true);
            });
        });

        // Mouse Hover: Smart Pause & Resume
        slider.addEventListener('mouseenter', () => pauseAutoplay());
        slider.addEventListener('mouseleave', () => resumeAutoplay());

        // Focus & Keyboard Navigation
        slider.addEventListener('focusin', () => pauseAutoplay());
        slider.addEventListener('focusout', (e) => {
            if (!slider.contains(e.relatedTarget)) {
                resumeAutoplay();
            }
        });

        slider.addEventListener('keydown', (e) => {
            if (e.key === 'ArrowLeft') {
                e.preventDefault();
                nextSlide(true); // Left chevron in RTL advances
            } else if (e.key === 'ArrowRight') {
                e.preventDefault();
                prevSlide(true); // Right chevron in RTL goes back
            }
        });

        // Touch Gestures (Mobile Swipe & Smart Reading Pause)
        let touchStartX = 0;
        let touchStartY = 0;
        let touchStartTime = 0;

        slider.addEventListener('touchstart', (e) => {
            pauseAutoplay();
            if (touchResumeTimer) {
                clearTimeout(touchResumeTimer);
                touchResumeTimer = null;
            }
            const touch = e.changedTouches[0];
            touchStartX = touch.clientX;
            touchStartY = touch.clientY;
            touchStartTime = Date.now();
        }, { passive: true });

        slider.addEventListener('touchend', (e) => {
            const touch = e.changedTouches[0];
            const deltaX = touch.clientX - touchStartX;
            const deltaY = touch.clientY - touchStartY;
            const timeElapsed = Date.now() - touchStartTime;

            // Check if horizontal swipe was intentional
            if (Math.abs(deltaX) > 40 && Math.abs(deltaX) > Math.abs(deltaY) && timeElapsed < 800) {
                if (deltaX < 0) {
                    nextSlide(true); // Swiped left -> next
                } else {
                    prevSlide(true); // Swiped right -> prev
                }
            }

            // Give mobile users 7 seconds of quiet reading time before resuming autoplay
            touchResumeTimer = setTimeout(() => {
                resumeAutoplay();
            }, 7000);
        }, { passive: true });

        // Page Visibility API: Pause when tab is inactive to preserve battery
        document.addEventListener('visibilitychange', () => {
            if (document.hidden) {
                pauseAutoplay();
            } else {
                resumeAutoplay();
            }
        });

        // Start autoplay loop
        startAutoplay();
    };

    initHeroSlider();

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

    // 3. Reusable Carousel Controls (Category & New Arrivals)
    const setupCarousel = (scrollAttr, prevAttr, nextAttr) => {
        const scrollContainer = document.querySelector(`[${scrollAttr}]`);
        if (!scrollContainer) {
            return;
        }

        const prevButtons = document.querySelectorAll(`[${prevAttr}]`);
        const nextButtons = document.querySelectorAll(`[${nextAttr}]`);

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

        // Desktop Mouse Drag-and-Snap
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

        // Accessible Keyboard Navigation (Arrow Keys)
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
    };

    // Initialize Category Carousel
    setupCarousel('data-category-scroll', 'data-category-prev', 'data-category-next');

    // Initialize New Arrivals Carousel
    setupCarousel('data-new-arrivals-scroll', 'data-new-arrivals-prev', 'data-new-arrivals-next');
})();
