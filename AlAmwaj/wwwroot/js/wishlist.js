/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Wishlist Engine
 * Handles:
 *  1. Persistent Rich Storage (ID, Name, Price, Image) in 'alamwaj:wishlist:v1'
 *  2. Header & Mobile Bottom Bar Real-time Badge Counters (exact cart match)
 *  3. Slide-Over Drawer Open/Close with Keyboard Trap
 *  4. Direct 1-Click Bridge to AlAmwajCart (Add Single & Add All)
 *  5. Reactive Broadcast Event 'al-amwaj:wishlist-changed' across pages
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var STORAGE_KEY = 'alamwaj:wishlist:v1';
    var LEGACY_KEY = 'alamwaj_wishlist_ids';
    var CHANGED_EVENT = 'al-amwaj:wishlist-changed';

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
    var counterFeedbackTimer = null;

    function cacheElements() {
        layer = document.querySelector('[data-wishlist-layer]');
        backdrop = document.querySelector('[data-wishlist-backdrop]');
        dialog = document.querySelector('[data-wishlist-dialog]');
        itemsContainer = document.querySelector('[data-wishlist-items]');
        emptyState = document.querySelector('[data-wishlist-empty]');
        footer = document.querySelector('[data-wishlist-footer]');
        template = document.querySelector('[data-wishlist-item-template]');
        headerCount = document.querySelector('[data-wishlist-header-count]');
        liveRegion = document.querySelector('[data-wishlist-live]');
    }

    // Read stored items
    function readWishlist() {
        try {
            var raw = localStorage.getItem(STORAGE_KEY);
            if (!raw) {
                // Check legacy array of numeric IDs if exists
                var legacy = localStorage.getItem(LEGACY_KEY);
                if (legacy) {
                    var ids = JSON.parse(legacy);
                    if (Array.isArray(ids)) {
                        return ids.map(function (id) {
                            return { id: parseInt(id, 10), name: '', price: 0, imageUrl: '', hasImage: false };
                        });
                    }
                }
                return [];
            }
            var parsed = JSON.parse(raw);
            if (!Array.isArray(parsed)) return [];
            return parsed.map(function (item) {
                return {
                    id: parseInt(item.id, 10),
                    name: item.name || '',
                    price: typeof item.price === 'number' ? item.price : (parseFloat(item.price) || 0),
                    imageUrl: item.imageUrl || '',
                    hasImage: Boolean(item.hasImage)
                };
            });
        } catch (_) {
            return [];
        }
    }

    // Save items to localStorage
    function saveWishlist(items) {
        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(items));
            // Keep legacy key synced for fallback
            var idList = items.map(function (it) { return it.id; });
            localStorage.setItem(LEGACY_KEY, JSON.stringify(idList));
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

    // Animate counter briefly on item addition (scale 1.25 for 240ms, exactly matching Cart)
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

    // Render Items in Drawer
    function renderList() {
        cacheElements();

        var items = readWishlist();
        updateCounters(items.length);

        if (!itemsContainer || !template) return;

        itemsContainer.innerHTML = '';

        if (items.length === 0) {
            // Show empty state, hide footer
            if (emptyState) {
                emptyState.classList.remove('hidden');
                emptyState.classList.add('flex');
            }
            if (footer) footer.hidden = true;
            return;
        }

        // Hide empty state, show footer
        if (emptyState) {
            emptyState.classList.remove('flex');
            emptyState.classList.add('hidden');
        }
        if (footer) footer.hidden = false;

        var fragment = document.createDocumentFragment();

        items.forEach(function (item) {
            var clone = template.content.cloneNode(true);
            var img = clone.querySelector('[data-wishlist-item-image]');
            var fallback = clone.querySelector('[data-wishlist-item-fallback]');
            var nameEl = clone.querySelector('[data-wishlist-item-name]');
            var priceEl = clone.querySelector('[data-wishlist-item-price]');
            var addCartBtn = clone.querySelector('[data-wishlist-item-add-cart]');
            var btnText = clone.querySelector('[data-wishlist-btn-text]');
            var removeBtn = clone.querySelector('[data-wishlist-item-remove]');

            if (nameEl) nameEl.textContent = item.name || ('منتج رقم #' + item.id);
            if (priceEl) priceEl.textContent = (item.price ? Number(item.price).toLocaleString('en-US') : '0') + ' ر.س';

            if (item.hasImage && item.imageUrl && img) {
                img.src = item.imageUrl;
                img.alt = item.name || '';
                if (fallback) fallback.classList.add('hidden');
            } else {
                if (img) img.classList.add('hidden');
                if (fallback) fallback.classList.remove('hidden');
            }

            // Bridge: Add single item to AlAmwajCart
            if (addCartBtn) {
                addCartBtn.addEventListener('click', function () {
                    if (window.AlAmwajCart && typeof window.AlAmwajCart.addProduct === 'function') {
                        window.AlAmwajCart.addProduct({
                            productId: item.id,
                            name: item.name || 'منتج صيد',
                            price: typeof item.price === 'number' ? item.price : (parseFloat(item.price) || 0),
                            imageUrl: item.imageUrl || '',
                            hasImage: Boolean(item.hasImage)
                        });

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
                });
            }

            // Remove single item
            if (removeBtn) {
                removeBtn.addEventListener('click', function () {
                    removeItem(item.id);
                });
            }

            fragment.appendChild(clone);
        });

        itemsContainer.appendChild(fragment);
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
        renderList();
        window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
            detail: { items: items }
        }));
    }

    // Open & Close Drawer
    function openDrawer() {
        cacheElements();
        if (!layer || !backdrop || !dialog) return;
        renderList();
        layer.hidden = false;
        requestAnimationFrame(function () {
            backdrop.setAttribute('data-open', 'true');
            dialog.setAttribute('data-open', 'true');
            dialog.focus();
        });
        document.body.classList.add('overflow-hidden');
    }

    function closeDrawer() {
        cacheElements();
        if (!layer || !backdrop || !dialog) return;
        backdrop.setAttribute('data-open', 'false');
        dialog.setAttribute('data-open', 'false');
        window.setTimeout(function () {
            layer.hidden = true;
            document.body.classList.remove('overflow-hidden');
        }, 200);
    }

    // Event Listeners Wiring
    function initListeners() {
        cacheElements();

        // Triggers (Desktop Header & Mobile Bottom Bar)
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
                if (window.confirm('هل تريد بالتأكيد إفراغ قائمة المفضلة بالكامل؟')) {
                    clearWishlist();
                }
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
            if (e.key === 'Escape' && dialog && dialog.getAttribute('data-open') === 'true') {
                closeDrawer();
            }
        });

        // Sync across tabs / windows
        window.addEventListener('storage', function (e) {
            if (e.key === STORAGE_KEY || e.key === LEGACY_KEY) {
                var items = readWishlist();
                updateCounters(items.length);
                renderList();
                window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
                    detail: { items: items }
                }));
            }
        });

        // Sync on page navigation (Back/Forward Cache)
        window.addEventListener('pageshow', function () {
            var items = readWishlist();
            updateCounters(items.length);
            renderList();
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

    // Instant counter update immediately when script runs on any page
    updateCounters(readWishlist().length);

    // Initial boot
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () {
            initListeners();
            renderList();
            window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
                detail: { items: readWishlist() }
            }));
        });
    } else {
        initListeners();
        renderList();
        window.dispatchEvent(new CustomEvent(CHANGED_EVENT, {
            detail: { items: readWishlist() }
        }));
    }

})(window, document);
