/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Wishlist Engine
 * Optimized for mobile performance: Lazy rendering, In-memory caching,
 * single-storage write, and event delegation.
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var STORAGE_KEY = 'alamwaj:wishlist:v1';
    var LEGACY_KEY = 'alamwaj_wishlist_ids';
    var CHANGED_EVENT = 'al-amwaj:wishlist-changed';

    // In-memory state cache
    var memoryWishlist = null;
    var isDrawerRendered = false;

    // Elements Cache
    var layer = null;
    var backdrop = null;
    var dialog = null;
    var itemsContainer = null;
    var emptyState = null;
    var footer = null;
    var template = null;
    var headerCount = null;
    var liveRegion = null;
    var clearControls = null;
    var clearConfirmation = null;
    var clearCancelButton = null;
    var clearConfirmButton = null;
    var counterFeedbackTimer = null;
    var closeTimer = null;
    var previousFocus = null;
    var clearRequestFocus = null;
    var bodyWasLocked = false;
    var isOpen = false;
    var isClearConfirmationVisible = false;

    function cacheElements() {
        if (!layer) layer = document.querySelector('[data-wishlist-layer]');
        if (!backdrop) backdrop = document.querySelector('[data-wishlist-backdrop]');
        if (!dialog) dialog = document.querySelector('[data-wishlist-dialog]');
        if (!itemsContainer) itemsContainer = document.querySelector('[data-wishlist-items]');
        if (!emptyState) emptyState = document.querySelector('[data-wishlist-empty]');
        if (!footer) footer = document.querySelector('[data-wishlist-footer]');
        if (!template) template = document.querySelector('[data-wishlist-item-template]');
        if (!headerCount) headerCount = document.querySelector('[data-wishlist-header-count]');
        if (!liveRegion) liveRegion = document.querySelector('[data-wishlist-live]');
        if (!clearControls) clearControls = document.querySelector('[data-wishlist-clear-controls]');
        if (!clearConfirmation) clearConfirmation = document.querySelector('[data-wishlist-clear-confirmation]');
        if (!clearCancelButton) clearCancelButton = document.querySelector('[data-wishlist-clear-cancel]');
        if (!clearConfirmButton) clearConfirmButton = document.querySelector('[data-wishlist-clear-confirm]');
    }

    function setClearConfirmation(visible, restoreFocus) {
        cacheElements();
        isClearConfirmationVisible = Boolean(visible);
        if (clearControls) clearControls.hidden = isClearConfirmationVisible;
        if (clearConfirmation) clearConfirmation.hidden = !isClearConfirmationVisible;
        if (clearConfirmButton) clearConfirmButton.disabled = false;

        if (isClearConfirmationVisible) {
            window.requestAnimationFrame(function () {
                if (isClearConfirmationVisible && clearCancelButton) {
                    clearCancelButton.focus({ preventScroll: true });
                }
            });
        } else if (restoreFocus && clearRequestFocus && typeof clearRequestFocus.focus === 'function') {
            clearRequestFocus.focus({ preventScroll: true });
        }
    }

    // Read stored items with In-Memory Caching and One-time Legacy Migration
    function readWishlist() {
        if (memoryWishlist !== null) return memoryWishlist;

        try {
            var raw = localStorage.getItem(STORAGE_KEY);
            if (!raw) {
                // One-time legacy migration if older key exists
                var legacy = localStorage.getItem(LEGACY_KEY);
                if (legacy) {
                    var ids = JSON.parse(legacy);
                    if (Array.isArray(ids)) {
                        memoryWishlist = ids.map(function (id) {
                            return { id: parseInt(id, 10), name: '', price: 0, imageUrl: '', hasImage: false };
                        });
                        try {
                            localStorage.setItem(STORAGE_KEY, JSON.stringify(memoryWishlist));
                            localStorage.removeItem(LEGACY_KEY); // Clean up legacy key permanently
                        } catch (_) {}
                        return memoryWishlist;
                    }
                }
                memoryWishlist = [];
                return memoryWishlist;
            }

            var parsed = JSON.parse(raw);
            if (!Array.isArray(parsed)) {
                memoryWishlist = [];
                return memoryWishlist;
            }

            memoryWishlist = parsed.map(function (item) {
                return {
                    id: parseInt(item.id, 10),
                    name: item.name || '',
                    price: typeof item.price === 'number' ? item.price : (parseFloat(item.price) || 0),
                    imageUrl: item.imageUrl || '',
                    hasImage: Boolean(item.hasImage)
                };
            });
            return memoryWishlist;
        } catch (_) {
            memoryWishlist = [];
            return memoryWishlist;
        }
    }

    // Save items to localStorage (Single Key Write — no double writing)
    function saveWishlist(items) {
        memoryWishlist = items;
        isDrawerRendered = false;
        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(items));
        } catch (_) {}
    }

    function announce(message) {
        if (!liveRegion) liveRegion = document.querySelector('[data-wishlist-live]');
        if (liveRegion) {
            liveRegion.textContent = '';
            window.setTimeout(function () {
                liveRegion.textContent = message;
            }, 50);
        }
    }

    // Animate counter briefly on item addition
    function animateCounter() {
        var countElements = document.querySelectorAll('[data-wishlist-count]');
        if (!countElements.length) return;

        if (counterFeedbackTimer !== null) {
            window.clearTimeout(counterFeedbackTimer);
            counterFeedbackTimer = null;
        }

        countElements.forEach(function (el) {
            el.removeAttribute('data-wishlist-counter-active');
        });

        requestAnimationFrame(function () {
            countElements.forEach(function (el) {
                el.setAttribute('data-wishlist-counter-active', 'true');
            });
            counterFeedbackTimer = window.setTimeout(function () {
                countElements.forEach(function (el) {
                    el.removeAttribute('data-wishlist-counter-active');
                });
                counterFeedbackTimer = null;
            }, 240);
        });
    }

    // Update Counter Badges in Header & Mobile Bar (instant sync)
    function updateCounters(count) {
        var badges = document.querySelectorAll('[data-wishlist-count]');
        badges.forEach(function (badge) {
            var bdi = badge.querySelector('bdi') || badge;
            bdi.textContent = count > 99 ? '99+' : String(count);
        });

        if (!headerCount) headerCount = document.querySelector('[data-wishlist-header-count]');
        if (headerCount) {
            headerCount.textContent = count;
        }
    }

    // Render Items in Drawer (Lazy - only when opened or dirty)
    function renderList() {
        cacheElements();

        var items = readWishlist();
        updateCounters(items.length);

        if (!itemsContainer || !template) return;

        itemsContainer.innerHTML = '';

        if (items.length === 0) {
            if (emptyState) {
                emptyState.classList.remove('hidden');
                emptyState.classList.add('flex');
            }
            if (footer) footer.hidden = true;
            setClearConfirmation(false, false);
            isDrawerRendered = true;
            return;
        }

        if (emptyState) {
            emptyState.classList.remove('flex');
            emptyState.classList.add('hidden');
        }
        if (footer) footer.hidden = false;
        setClearConfirmation(false, false);

        var fragment = document.createDocumentFragment();

        items.forEach(function (item) {
            var clone = template.content.cloneNode(true);
            var itemLi = clone.querySelector('[data-wishlist-item]');
            var img = clone.querySelector('[data-wishlist-item-image]');
            var fallback = clone.querySelector('[data-wishlist-item-fallback]');
            var nameEl = clone.querySelector('[data-wishlist-item-name]');
            var priceEl = clone.querySelector('[data-wishlist-item-price]');
            var addCartBtn = clone.querySelector('[data-wishlist-item-add-cart]');
            var removeBtn = clone.querySelector('[data-wishlist-item-remove]');

            if (itemLi) itemLi.setAttribute('data-id', item.id);
            if (addCartBtn) addCartBtn.setAttribute('data-id', item.id);
            if (removeBtn) removeBtn.setAttribute('data-id', item.id);

            if (nameEl) nameEl.textContent = item.name || ('منتج رقم #' + item.id);
            var sym = (window.AlAmwajStoreSettings && window.AlAmwajStoreSettings.currencySymbol) || 'ر.س';
            if (priceEl) priceEl.textContent = (item.price ? Number(item.price).toLocaleString('en-US') : '0') + ' ' + sym;

            if (item.hasImage && item.imageUrl && img) {
                img.src = item.imageUrl;
                img.alt = item.name || '';
                img.classList.remove('hidden');
                img.onerror = function () {
                    this.onerror = null;
                    this.src = '/images/amwaj-placeholder.webp';
                };
                if (fallback) fallback.classList.add('hidden');
            } else {
                if (img) {
                    img.src = '/images/amwaj-placeholder.webp';
                    img.alt = item.name || '';
                    img.classList.remove('hidden');
                }
                if (fallback) fallback.classList.add('hidden');
            }

            fragment.appendChild(clone);
        });

        itemsContainer.appendChild(fragment);
        isDrawerRendered = true;
    }

    // Public Operations
    function hasItem(id) {
        if (!id) return false;
        var numId = parseInt(id, 10);
        if (isNaN(numId)) return false;
        return readWishlist().some(function (it) { return it.id === numId; });
    }

    function addItem(product) {
        if (!product || !product.id) return;
        var numId = parseInt(product.id, 10);
        if (isNaN(numId)) return;
        var items = readWishlist();
        if (items.some(function (it) { return it.id === numId; })) return;

        items.push({
            id: numId,
            name: product.name || '',
            price: typeof product.price === 'number' ? product.price : (parseFloat(product.price) || 0),
            imageUrl: product.imageUrl || '',
            hasImage: Boolean(product.hasImage)
        });

        saveWishlist(items);
        animateCounter();
        dispatchChanged();
        announce('تمت إضافة المنتج إلى قائمة المفضلة');
    }

    function removeItem(id) {
        if (!id) return;
        var numId = parseInt(id, 10);
        if (isNaN(numId)) return;
        var items = readWishlist().filter(function (it) { return it.id !== numId; });
        saveWishlist(items);
        dispatchChanged();
        announce('تم حذف المنتج من قائمة المفضلة');
    }

    function toggleItem(product) {
        if (!product || !product.id) return false;
        var numId = parseInt(product.id, 10);
        if (hasItem(numId)) {
            removeItem(numId);
            return false;
        } else {
            addItem(product);
            return true;
        }
    }

    function clearWishlist() {
        saveWishlist([]);
        dispatchChanged();
        announce('تم إفراغ قائمة المفضلة');
    }

    // Bridge: Add all items to cart
    function addAllToCart() {
        var items = readWishlist();
        if (items.length === 0) return;

        if (window.AlAmwajCart && typeof window.AlAmwajCart.addProduct === 'function') {
            items.forEach(function (item) {
                window.AlAmwajCart.addProduct({
                    productId: item.id,
                    name: item.name || 'منتج صيد',
                    price: typeof item.price === 'number' ? item.price : (parseFloat(item.price) || 0),
                    imageUrl: item.imageUrl || '',
                    hasImage: Boolean(item.hasImage)
                });
            });

            // Visual feedback on Add All button
            var addAllBtn = document.querySelector('[data-wishlist-add-all-to-cart]');
            if (addAllBtn) {
                var originalHtml = addAllBtn.innerHTML;
                addAllBtn.innerHTML = '<span>تم نقل جميع المنتجات إلى السلة بنجاح ✓</span>';
                addAllBtn.classList.remove('bg-[#0A2A50]');
                addAllBtn.classList.add('bg-emerald-700');
                window.setTimeout(function () {
                    addAllBtn.innerHTML = originalHtml;
                    addAllBtn.classList.remove('bg-emerald-700');
                    addAllBtn.classList.add('bg-[#0A2A50]');
                }, 1800);
            }
        }
    }

    function dispatchChanged() {
        var items = readWishlist();
        updateCounters(items.length);

        // Only update DOM if the drawer is actively visible to the user
        if (dialog && dialog.getAttribute('data-open') === 'true') {
            renderList();
        } else {
            isDrawerRendered = false;
        }

        window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
            detail: { items: items }
        }));
    }

    // Open & Close Drawer (Lazy Rendering triggers here)
    function openDrawer() {
        cacheElements();
        if (!layer || !backdrop || !dialog) return;

        if (isOpen) {
            dialog.focus({ preventScroll: true });
            return;
        }

        if (closeTimer !== null) {
            window.clearTimeout(closeTimer);
            closeTimer = null;
        }

        if (!isDrawerRendered) {
            renderList();
        }

        previousFocus = document.activeElement;
        bodyWasLocked = document.body.classList.contains('overflow-hidden');
        isOpen = true;
        layer.hidden = false;
        requestAnimationFrame(function () {
            if (!isOpen) return;
            backdrop.setAttribute('data-open', 'true');
            dialog.setAttribute('data-open', 'true');
            dialog.focus({ preventScroll: true });
        });
        document.body.classList.add('overflow-hidden');
    }

    function closeDrawer() {
        cacheElements();
        if (!layer || !backdrop || !dialog || !isOpen) return;
        isOpen = false;
        backdrop.setAttribute('data-open', 'false');
        dialog.setAttribute('data-open', 'false');
        setClearConfirmation(false, false);
        closeTimer = window.setTimeout(function () {
            closeTimer = null;
            if (isOpen) return;
            layer.hidden = true;
            if (!bodyWasLocked) document.body.classList.remove('overflow-hidden');
            if (previousFocus && typeof previousFocus.focus === 'function') {
                previousFocus.focus({ preventScroll: true });
            }
        }, 200);
    }

    function trapFocus(event) {
        if (!isOpen || event.key !== 'Tab' || !dialog) return;
        var focusable = Array.prototype.slice.call(dialog.querySelectorAll(
            'a[href]:not([aria-disabled="true"]), button:not([disabled]), input:not([disabled]), [tabindex]:not([tabindex="-1"])'
        )).filter(function (element) {
            return !element.hidden && element.getClientRects().length > 0;
        });
        if (!focusable.length) return;
        var first = focusable[0];
        var last = focusable[focusable.length - 1];
        if (event.shiftKey && (document.activeElement === first || document.activeElement === dialog)) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
            event.preventDefault();
            first.focus();
        }
    }

    // Event Listeners Wiring with Event Delegation
    function initListeners() {
        cacheElements();

        // Event delegation for items inside the wishlist list
        if (itemsContainer) {
            itemsContainer.addEventListener('click', function (e) {
                var removeBtn = e.target.closest('[data-wishlist-item-remove]');
                if (removeBtn) {
                    var removeId = removeBtn.getAttribute('data-id');
                    if (removeId) removeItem(removeId);
                    return;
                }

                var addCartBtn = e.target.closest('[data-wishlist-item-add-cart]');
                if (addCartBtn) {
                    var prodId = parseInt(addCartBtn.getAttribute('data-id'), 10);
                    var item = readWishlist().find(function (it) { return it.id === prodId; });
                    if (item && window.AlAmwajCart && typeof window.AlAmwajCart.addProduct === 'function') {
                        window.AlAmwajCart.addProduct({
                            productId: item.id,
                            name: item.name || 'منتج صيد',
                            price: typeof item.price === 'number' ? item.price : (parseFloat(item.price) || 0),
                            imageUrl: item.imageUrl || '',
                            hasImage: Boolean(item.hasImage)
                        });

                        var btnText = addCartBtn.querySelector('[data-wishlist-btn-text]');
                        if (btnText) {
                            var originalText = btnText.textContent;
                            btnText.textContent = 'تمت الإضافة ✓';
                            addCartBtn.classList.remove('bg-[#0A2A50]');
                            addCartBtn.classList.add('bg-emerald-600');
                            window.setTimeout(function () {
                                btnText.textContent = originalText;
                                addCartBtn.classList.remove('bg-emerald-600');
                                addCartBtn.classList.add('bg-[#0A2A50]');
                            }, 1200);
                        }
                    }
                    return;
                }
            });
        }

        // Global triggers (Desktop Header & Mobile Bottom Bar)
        document.addEventListener('click', function (e) {
            var trigger = e.target.closest('[data-wishlist-trigger]');
            if (trigger) {
                e.preventDefault();
                openDrawer();
                return;
            }

            var closeBtn = e.target.closest('[data-wishlist-close]');
            if (closeBtn) {
                e.preventDefault();
                closeDrawer();
                return;
            }

            if (e.target.closest('[data-wishlist-browse-products]')) {
                closeDrawer();
                var productsSec = document.getElementById('products-section') || document.querySelector('[data-product-card]');
                if (productsSec) {
                    productsSec.scrollIntoView({ behavior: 'smooth' });
                }
                return;
            }

            var clearBtn = e.target.closest('[data-wishlist-clear-btn]');
            if (clearBtn) {
                e.preventDefault();
                if (readWishlist().length === 0 || isClearConfirmationVisible) return;
                clearRequestFocus = clearBtn;
                setClearConfirmation(true, false);
                return;
            }

            if (e.target.closest('[data-wishlist-clear-cancel]')) {
                e.preventDefault();
                setClearConfirmation(false, true);
                return;
            }

            var clearConfirm = e.target.closest('[data-wishlist-clear-confirm]');
            if (clearConfirm) {
                e.preventDefault();
                if (clearConfirm.disabled || !isClearConfirmationVisible) return;
                clearConfirm.disabled = true;
                clearWishlist();
                return;
            }

            var addAllBtn = e.target.closest('[data-wishlist-add-all-to-cart]');
            if (addAllBtn) {
                e.preventDefault();
                addAllToCart();
                return;
            }
        });

        if (backdrop) {
            backdrop.addEventListener('click', closeDrawer);
        }

        window.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && isClearConfirmationVisible) {
                e.preventDefault();
                setClearConfirmation(false, true);
            } else if (e.key === 'Escape' && isOpen) closeDrawer();
            else trapFocus(e);
        });

        // Sync across tabs / windows
        window.addEventListener('storage', function (e) {
            if (e.key === STORAGE_KEY || e.key === LEGACY_KEY) {
                memoryWishlist = null; // Invalidate cache
                isDrawerRendered = false;
                var items = readWishlist();
                updateCounters(items.length);
                if (dialog && dialog.getAttribute('data-open') === 'true') {
                    renderList();
                }
                window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
                    detail: { items: items }
                }));
            }
        });

        // Sync on page navigation (Back/Forward Cache)
        window.addEventListener('pageshow', function () {
            memoryWishlist = null; // Invalidate cache
            isDrawerRendered = false;
            var items = readWishlist();
            updateCounters(items.length);
            if (dialog && dialog.getAttribute('data-open') === 'true') {
                renderList();
            }
            window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
                detail: { items: items }
            }));
        });
    }

    // Expose API Globally
    window.AlAmwajWishlist = Object.freeze({
        getItems: readWishlist,
        hasItem: hasItem,
        addItem: addItem,
        removeItem: removeItem,
        toggleItem: toggleItem,
        clearWishlist: clearWishlist,
        open: openDrawer,
        close: closeDrawer,
        addAllToCart: addAllToCart,
        refresh: renderList,
        updateCounters: updateCounters
    });

    // Instant counter update on script execution (Zero DOM tree overhead)
    updateCounters(readWishlist().length);

    // Initial boot: Wire events and emit state without rendering hidden drawer
    function boot() {
        initListeners();
        window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
            detail: { items: readWishlist() }
        }));
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }

})(window, document);
