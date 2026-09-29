/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Catalog Filters Controller (Mobbin 2026)
 * Handles:
 *  - Slide-Up Sheet (Mobile) & Centered Modal Dialog (Desktop) transitions
 *  - High-contrast visual state updates (Never white-on-white)
 *  - Multiple Category selection & 'All Categories' mutual toggling
 *  - Symmetrical card alignment and unified heights
 *  - One-tap quick price preset shortcuts
 *  - Keyboard Accessibility & Backdrop dismissing
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var drawer = document.querySelector('[data-filter-drawer]');
    var backdrop = document.querySelector('[data-filter-backdrop]');
    var panel = document.querySelector('[data-filter-panel]');
    var form = document.getElementById('catalog-filter-form');
    var allCategoriesBtn = document.querySelector('[data-all-categories]');
    var lastFocusedElement = null;

    var focusableSelector = [
        'a[href]',
        'button:not([disabled])',
        'input:not([disabled])',
        'select:not([disabled])',
        'textarea:not([disabled])',
        '[tabindex]:not([tabindex="-1"])'
    ].join(',');

    function setTriggersExpanded(isExpanded) {
        document.querySelectorAll('[data-filter-trigger]').forEach(function (trigger) {
            trigger.setAttribute('aria-expanded', isExpanded ? 'true' : 'false');
            trigger.setAttribute('aria-controls', 'catalog-filter-drawer');
        });
    }

    function openDrawer() {
        if (!drawer || !backdrop || !panel) return;
        lastFocusedElement = document.activeElement;
        drawer.hidden = false;
        setTriggersExpanded(true);
        requestAnimationFrame(function () {
            backdrop.setAttribute('data-open', 'true');
            backdrop.classList.remove('opacity-0');
            backdrop.classList.add('opacity-100');

            panel.setAttribute('data-open', 'true');
            panel.classList.remove('translate-y-full', 'opacity-0', 'md:translate-y-4');
            panel.classList.add('translate-y-0', 'opacity-100', 'md:translate-y-0');

            var initialFocus = panel.querySelector('[data-filter-close]');
            if (initialFocus) initialFocus.focus();
        });
        document.body.classList.add('overflow-hidden');
    }

    function closeDrawer() {
        if (!drawer || !backdrop || !panel) return;
        setTriggersExpanded(false);
        backdrop.setAttribute('data-open', 'false');
        backdrop.classList.remove('opacity-100');
        backdrop.classList.add('opacity-0');

        panel.setAttribute('data-open', 'false');
        panel.classList.remove('translate-y-0', 'opacity-100', 'md:translate-y-0');
        panel.classList.add('translate-y-full', 'opacity-0', 'md:translate-y-4');

        window.setTimeout(function () {
            drawer.hidden = true;
            document.body.classList.remove('overflow-hidden');
            if (lastFocusedElement && document.contains(lastFocusedElement)) {
                lastFocusedElement.focus();
            }
        }, 300);
    }

    /**
     * Updates Sort Radio Card styling
     */
    function syncSortGroup() {
        var sortCards = document.querySelectorAll('[data-sort-card]');
        sortCards.forEach(function (card) {
            var radio = card.querySelector('input[type="radio"]');
            var indicator = card.querySelector('.radio-indicator');
            var checkIcon = indicator ? indicator.querySelector('svg') : null;
            if (!radio) return;

            if (radio.checked) {
                card.classList.remove('bg-white', 'text-[#0A2A50]', 'border-slate-300', 'shadow-2xs', 'hover:border-[#1B5FA8]', 'hover:bg-sky-50');
                card.classList.add('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]', 'shadow-xs', 'hover:shadow-md');
                if (indicator) {
                    indicator.classList.remove('border-2', 'border-slate-300', 'bg-white');
                    indicator.classList.add('bg-sky-400', 'text-[#0A2A50]');
                }
                if (checkIcon) {
                    checkIcon.classList.remove('opacity-0', 'scale-50');
                    checkIcon.classList.add('opacity-100', 'scale-100');
                }
            } else {
                card.classList.remove('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]', 'shadow-xs');
                card.classList.add('bg-white', 'text-[#0A2A50]', 'border-slate-300', 'shadow-2xs', 'hover:border-[#1B5FA8]', 'hover:bg-sky-50', 'hover:shadow-md');
                if (indicator) {
                    indicator.classList.remove('bg-sky-400', 'text-[#0A2A50]');
                    indicator.classList.add('border-2', 'border-slate-300', 'bg-white');
                }
                if (checkIcon) {
                    checkIcon.classList.remove('opacity-100', 'scale-100');
                    checkIcon.classList.add('opacity-0', 'scale-50');
                }
            }
        });
    }

    /**
     * Updates an individual Category Card styling
     */
    function updateCategoryCardState(card, isChecked) {
        if (!card) return;
        var indicator = card.querySelector('.checkbox-indicator');
        var checkIcon = indicator ? indicator.querySelector('svg') : null;

        if (isChecked) {
            card.classList.remove('bg-white', 'text-[#0A2A50]', 'border-slate-300', 'shadow-2xs', 'hover:border-[#1B5FA8]', 'hover:bg-sky-50');
            card.classList.add('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]', 'shadow-xs', 'hover:shadow-md');
            if (indicator) {
                indicator.classList.remove('border-2', 'border-slate-300', 'bg-white');
                indicator.classList.add('bg-sky-400', 'text-[#0A2A50]');
            }
            if (checkIcon) {
                checkIcon.classList.remove('opacity-0', 'scale-50');
                checkIcon.classList.add('opacity-100', 'scale-100');
            }
        } else {
            card.classList.remove('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]', 'shadow-xs');
            card.classList.add('bg-white', 'text-[#0A2A50]', 'border-slate-300', 'shadow-2xs', 'hover:border-[#1B5FA8]', 'hover:bg-sky-50', 'hover:shadow-md');
            if (indicator) {
                indicator.classList.remove('bg-sky-400', 'text-[#0A2A50]');
                indicator.classList.add('border-2', 'border-slate-300', 'bg-white');
            }
            if (checkIcon) {
                checkIcon.classList.remove('opacity-100', 'scale-100');
                checkIcon.classList.add('opacity-0', 'scale-50');
            }
        }
    }

    /**
     * Updates 'All Categories' button state
     */
    function updateAllCategoriesBtnState(isActive) {
        if (!allCategoriesBtn) return;
        var indicator = allCategoriesBtn.querySelector('.all-check-indicator');
        var checkIcon = indicator ? indicator.querySelector('svg') : null;
        var badge = allCategoriesBtn.querySelector('.all-badge');

        if (isActive) {
            allCategoriesBtn.classList.remove('bg-white', 'text-[#0A2A50]', 'border-slate-300', 'shadow-2xs', 'hover:border-[#1B5FA8]', 'hover:bg-sky-50');
            allCategoriesBtn.classList.add('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]', 'shadow-xs', 'hover:shadow-md');
            if (indicator) {
                indicator.classList.remove('border-2', 'border-slate-300', 'bg-white');
                indicator.classList.add('bg-sky-400', 'text-[#0A2A50]');
            }
            if (checkIcon) {
                checkIcon.classList.remove('opacity-0', 'scale-50');
                checkIcon.classList.add('opacity-100', 'scale-100');
            }
            if (badge) {
                badge.classList.remove('text-slate-400');
                badge.classList.add('text-sky-200');
            }
        } else {
            allCategoriesBtn.classList.remove('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]', 'shadow-xs');
            allCategoriesBtn.classList.add('bg-white', 'text-[#0A2A50]', 'border-slate-300', 'shadow-2xs', 'hover:border-[#1B5FA8]', 'hover:bg-sky-50', 'hover:shadow-md');
            if (indicator) {
                indicator.classList.remove('bg-sky-400', 'text-[#0A2A50]');
                indicator.classList.add('border-2', 'border-slate-300', 'bg-white');
            }
            if (checkIcon) {
                checkIcon.classList.remove('opacity-100', 'scale-100');
                checkIcon.classList.add('opacity-0', 'scale-50');
            }
            if (badge) {
                badge.classList.remove('text-sky-200');
                badge.classList.add('text-slate-400');
            }
        }
    }

    /**
     * Synchronizes Category Checkboxes & 'All Categories' state
     */
    function syncCategories() {
        var categoryCheckboxes = document.querySelectorAll('[data-category-input]');
        var checkedCount = 0;

        categoryCheckboxes.forEach(function (cb) {
            var card = cb.closest('[data-category-card]');
            updateCategoryCardState(card, cb.checked);
            if (cb.checked) checkedCount++;
        });

        updateAllCategoriesBtnState(checkedCount === 0);
    }

    function initListeners() {
        // Open & close triggers
        document.addEventListener('click', function (e) {
            var trigger = e.target.closest('[data-filter-trigger]');
            if (trigger) {
                e.preventDefault();
                openDrawer();
                return;
            }

            var closeBtn = e.target.closest('[data-filter-close]');
            if (closeBtn) {
                e.preventDefault();
                closeDrawer();
                return;
            }

            // 'All Categories' button click
            var allCats = e.target.closest('[data-all-categories]');
            if (allCats) {
                e.preventDefault();
                var categoryCheckboxes = document.querySelectorAll('[data-category-input]');
                categoryCheckboxes.forEach(function (cb) {
                    cb.checked = false;
                });
                syncCategories();
                return;
            }

            // Quick price presets handler
            var presetBtn = e.target.closest('[data-price-presets] button');
            if (presetBtn) {
                e.preventDefault();
                var minInput = document.getElementById('filter-min-price');
                var maxInput = document.getElementById('filter-max-price');
                var minVal = presetBtn.getAttribute('data-min') || '';
                var maxVal = presetBtn.getAttribute('data-max') || '';

                if (minInput) minInput.value = minVal;
                if (maxInput) maxInput.value = maxVal;

                var presetContainer = presetBtn.closest('[data-price-presets]');
                if (presetContainer) {
                    presetContainer.querySelectorAll('button').forEach(function (btn) {
                        btn.classList.remove('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]');
                        btn.classList.add('border-slate-300', 'bg-white', 'text-[#0A2A50]');
                    });
                    presetBtn.classList.remove('border-slate-300', 'bg-white', 'text-[#0A2A50]');
                    presetBtn.classList.add('bg-[#0A2A50]', 'text-white', 'border-[#0A2A50]');
                }
                return;
            }
        });

        // Close on backdrop click
        if (backdrop) {
            backdrop.addEventListener('click', closeDrawer);
        }

        // Close on Escape key
        window.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && drawer && !drawer.hidden) {
                closeDrawer();
                return;
            }

            if (e.key === 'Tab' && drawer && !drawer.hidden && panel) {
                var focusableElements = Array.prototype.slice.call(panel.querySelectorAll(focusableSelector))
                    .filter(function (element) {
                        return element.offsetParent !== null;
                    });

                if (focusableElements.length === 0) {
                    e.preventDefault();
                    return;
                }

                var firstElement = focusableElements[0];
                var lastElement = focusableElements[focusableElements.length - 1];

                if (e.shiftKey && document.activeElement === firstElement) {
                    e.preventDefault();
                    lastElement.focus();
                } else if (!e.shiftKey && document.activeElement === lastElement) {
                    e.preventDefault();
                    firstElement.focus();
                }
            }
        });

        // Live input change event handling
        if (form) {
            form.addEventListener('change', function (e) {
                var target = e.target;
                if (target.matches('[data-sort-input]')) {
                    syncSortGroup();
                } else if (target.matches('[data-category-input]')) {
                    syncCategories();
                } else if (target.matches('[data-brand-input]')) {
                    var label = target.closest('[data-brand-option]');
                    if (label) {
                        if (target.checked) {
                            label.classList.remove('border-slate-100', 'bg-[#F8FAFC]', 'text-slate-700');
                            label.classList.add('bg-sky-50', 'border-[#1B5FA8]', 'text-[#0A2A50]', 'shadow-2xs');
                        } else {
                            label.classList.remove('bg-sky-50', 'border-[#1B5FA8]', 'text-[#0A2A50]', 'shadow-2xs');
                            label.classList.add('border-slate-100', 'bg-[#F8FAFC]', 'text-slate-700');
                        }
                    }
                }
            });
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initListeners);
    } else {
        initListeners();
    }

    setTriggersExpanded(false);
})(window, document);
