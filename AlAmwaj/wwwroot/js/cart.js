/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Cart & WhatsApp Order Engine
 * Ultra-lightweight, high-performance, mobile-first architecture.
 * Features:
 *  - Fast In-memory state with single-key localStorage synchronization
 *  - Slide-Over Drawer Controller with Event Delegation (Zero memory leaks)
 *  - Interactive Toast Feedback with hover pause
 *  - WhatsApp order formatting with direct link & fallback clipboard copy
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var STORAGE_KEY = 'al-amwaj:cart:v1';
    var CART_VERSION = 1;
    var MAX_QUANTITY = 99;
    var MAX_NAME_LENGTH = 200;
    var CART_CHANGED_EVENT = 'al-amwaj:cart-changed';
    var CART_OPEN_REQUESTED_EVENT = 'al-amwaj:cart-open-requested';
    var TOAST_DURATION_MS = 4000;
    var MAX_PRACTICAL_WHATSAPP_URL_LENGTH = 8000;

    // In-memory state cache
    var memoryCart = null;
    var toastController = null;
    var drawerController = null;
    var counterFeedbackTimer = null;

    function getWhatsAppNumber() {
        var el = document.querySelector('[data-cart-whatsapp-number]');
        return (el && el.getAttribute('data-cart-whatsapp-number')) || '967777050905';
    }

    function getPhoneCopyValue() {
        var el = document.querySelector('[data-cart-copy-phone]');
        return (el && el.getAttribute('data-copy-value')) || ('+' + getWhatsAppNumber());
    }

    function createEmptyCart() {
        return {
            version: CART_VERSION,
            items: []
        };
    }

    function cloneCart(cart) {
        return {
            version: CART_VERSION,
            items: (cart && Array.isArray(cart.items) ? cart.items : []).map(function (item) {
                return {
                    productId: item.productId,
                    name: item.name || '',
                    quantity: item.quantity || 1,
                    price: typeof item.price === 'number' ? item.price : 0,
                    imageUrl: item.imageUrl || '',
                    hasImage: Boolean(item.hasImage)
                };
            })
        };
    }

    function normalizeName(value) {
        if (typeof value !== 'string') return '';
        return value.trim().slice(0, MAX_NAME_LENGTH);
    }

    function normalizeImageUrl(value) {
        if (typeof value !== 'string') return '';
        var candidate = value.trim();
        if (!candidate || candidate.length > 2048) return '';
        try {
            var parsed = new window.URL(candidate, document.baseURI);
            if (parsed.protocol === 'http:' || parsed.protocol === 'https:') {
                return candidate;
            }
        } catch (_) {}
        return '';
    }

    function normalizeCart(raw) {
        if (!raw || typeof raw !== 'object') return createEmptyCart();
        var items = Array.isArray(raw.items) ? raw.items : [];
        var cleanItems = [];
        var seenIds = Object.create(null);

        items.forEach(function (item) {
            if (!item || typeof item !== 'object') return;
            var id = Number(item.productId);
            if (!Number.isInteger(id) || id <= 0 || seenIds[id]) return;

            var qty = parseInt(item.quantity, 10);
            if (isNaN(qty) || qty <= 0) qty = 1;
            if (qty > MAX_QUANTITY) qty = MAX_QUANTITY;

            var price = typeof item.price === 'number' ? item.price : parseFloat(item.price);
            if (isNaN(price) || price < 0) price = 0;

            seenIds[id] = true;
            cleanItems.push({
                productId: id,
                name: normalizeName(item.name || ('منتج #' + id)),
                quantity: qty,
                price: price,
                imageUrl: normalizeImageUrl(item.imageUrl),
                hasImage: Boolean(item.hasImage || item.imageUrl)
            });
        });

        return {
            version: CART_VERSION,
            items: cleanItems
        };
    }

    // Read stored cart with in-memory caching
    function readCart() {
        if (memoryCart !== null) return memoryCart;

        try {
            var raw = localStorage.getItem(STORAGE_KEY);
            if (!raw) {
                memoryCart = createEmptyCart();
                return memoryCart;
            }
            memoryCart = normalizeCart(JSON.parse(raw));
            return memoryCart;
        } catch (_) {
            memoryCart = createEmptyCart();
            return memoryCart;
        }
    }

    // Save cart with single storage write
    function saveCart(cart) {
        var clean = normalizeCart(cart);
        memoryCart = clean;
        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(clean));
        } catch (_) {}
        updateCounter(clean);
        return clean;
    }

    function getTotalQuantity(cart) {
        return (cart && Array.isArray(cart.items) ? cart.items : []).reduce(function (sum, item) {
            return sum + (item.quantity || 0);
        }, 0);
    }

    function getTotalPrice(cart) {
        return (cart && Array.isArray(cart.items) ? cart.items : []).reduce(function (sum, item) {
            return sum + ((item.price || 0) * (item.quantity || 0));
        }, 0);
    }

    function animateCounter() {
        var countElements = document.querySelectorAll('[data-cart-count]');
        if (!countElements.length) return;

        if (counterFeedbackTimer !== null) {
            window.clearTimeout(counterFeedbackTimer);
            counterFeedbackTimer = null;
        }

        countElements.forEach(function (el) {
            el.removeAttribute('data-cart-counter-active');
        });

        window.requestAnimationFrame(function () {
            countElements.forEach(function (el) {
                el.setAttribute('data-cart-counter-active', 'true');
            });
            counterFeedbackTimer = window.setTimeout(function () {
                countElements.forEach(function (el) {
                    el.removeAttribute('data-cart-counter-active');
                });
                counterFeedbackTimer = null;
            }, 200);
        });
    }

    function updateCounter(cart) {
        var count = getTotalQuantity(cart);
        var display = count > 99 ? '99+' : String(count);

        var badges = document.querySelectorAll('[data-cart-count]');
        badges.forEach(function (badge) {
            var bdi = badge.querySelector('bdi') || badge;
            bdi.textContent = display;
        });

        var headerCount = document.querySelector('[data-cart-header-count]');
        if (headerCount) {
            headerCount.textContent = count;
        }
    }

    function dispatchCartChanged(cart, source) {
        window.dispatchEvent(new window.CustomEvent(CART_CHANGED_EVENT, {
            detail: {
                cart: cloneCart(cart),
                source: source || 'direct'
            }
        }));
    }

    // Build formatted Arabic WhatsApp order message
    function buildOrderMessage(cart) {
        var clean = normalizeCart(cart);
        if (!clean.items.length) return '';

        var totalAmount = 0;
        var lines = [
            'السلام عليكم، أرغب في تأكيد طلبي من محلات الأمواج لمعدات الصيد البحرية:',
            ''
        ];

        clean.items.forEach(function (item, index) {
            var itemTotal = (item.price || 0) * item.quantity;
            totalAmount += itemTotal;
            lines.push((index + 1) + '. ' + item.name + ' × ' + item.quantity + (item.price ? ' (' + itemTotal.toLocaleString('en-US') + ' ر.س)' : ''));
        });

        if (totalAmount > 0) {
            lines.push('');
            lines.push('المجموع الإجمالي: ' + totalAmount.toLocaleString('en-US') + ' ر.س');
        }

        return lines.join('\n');
    }

    function buildWhatsAppUrl(message) {
        return 'https://wa.me/' + getWhatsAppNumber() + '?text=' + encodeURIComponent(message);
    }

    function copyText(value) {
        if (!window.navigator || !window.navigator.clipboard || typeof window.navigator.clipboard.writeText !== 'function') {
            return window.Promise.resolve(false);
        }
        return window.navigator.clipboard.writeText(value).then(function () {
            return true;
        }, function () {
            return false;
        });
    }

    // =========================================================================
    // Cart Dialog / Slide-Over Drawer Controller
    // =========================================================================
    function createCartDialogController() {
        var layer = document.querySelector('[data-cart-layer]');
        var dialog = document.querySelector('[data-cart-dialog]');
        var backdrop = document.querySelector('[data-cart-backdrop]');
        var itemsContainer = document.querySelector('[data-cart-items]');
        var emptyState = document.querySelector('[data-cart-empty]');
        var template = document.querySelector('[data-cart-item-template]');
        var subtotalEl = document.querySelector('[data-cart-subtotal]');
        var totalEl = document.querySelector('[data-cart-total]');
        var whatsappBtn = document.querySelector('[data-cart-whatsapp-order]');
        var clearBtn = document.querySelector('[data-cart-clear]');
        var copyPhoneBtn = document.querySelector('[data-cart-copy-phone]');
        var liveRegion = document.querySelector('[data-cart-live]');

        var isOpen = false;

        function announce(msg) {
            if (liveRegion) {
                liveRegion.textContent = '';
                window.setTimeout(function () {
                    liveRegion.textContent = msg;
                }, 40);
            }
        }

        function render() {
            var cart = readCart();
            updateCounter(cart);

            if (!itemsContainer || !template) return;

            itemsContainer.innerHTML = '';

            if (!cart.items.length) {
                if (emptyState) {
                    emptyState.classList.remove('hidden');
                    emptyState.classList.add('flex');
                }
                if (subtotalEl) subtotalEl.textContent = '0 ر.س';
                if (totalEl) totalEl.textContent = '0 ر.س';
                if (whatsappBtn) {
                    whatsappBtn.classList.add('opacity-50', 'pointer-events-none');
                    whatsappBtn.removeAttribute('href');
                }
                return;
            }

            if (emptyState) {
                emptyState.classList.remove('flex');
                emptyState.classList.add('hidden');
            }

            var totalPrice = getTotalPrice(cart);
            var formattedTotal = totalPrice.toLocaleString('en-US') + ' ر.س';
            if (subtotalEl) subtotalEl.textContent = formattedTotal;
            if (totalEl) totalEl.textContent = formattedTotal;

            if (whatsappBtn) {
                whatsappBtn.classList.remove('opacity-50', 'pointer-events-none');
                var orderMsg = buildOrderMessage(cart);
                var waUrl = buildWhatsAppUrl(orderMsg);
                if (waUrl.length <= MAX_PRACTICAL_WHATSAPP_URL_LENGTH) {
                    whatsappBtn.href = waUrl;
                } else {
                    whatsappBtn.removeAttribute('href');
                }
            }

            var fragment = document.createDocumentFragment();

            cart.items.forEach(function (item) {
                var clone = template.content.cloneNode(true);
                var li = clone.querySelector('[data-cart-item]');
                var img = clone.querySelector('[data-cart-item-image]');
                var fallback = clone.querySelector('[data-cart-item-fallback]');
                var nameEl = clone.querySelector('[data-cart-item-name]');
                var priceEl = clone.querySelector('[data-cart-item-price]');
                var qtyInput = clone.querySelector('[data-cart-item-quantity]');
                var plusBtn = clone.querySelector('[data-cart-quantity-plus]');
                var minusBtn = clone.querySelector('[data-cart-quantity-minus]');
                var removeBtn = clone.querySelector('[data-cart-item-remove]');

                if (li) li.setAttribute('data-product-id', item.productId);
                if (plusBtn) plusBtn.setAttribute('data-product-id', item.productId);
                if (minusBtn) minusBtn.setAttribute('data-product-id', item.productId);
                if (removeBtn) removeBtn.setAttribute('data-product-id', item.productId);

                if (nameEl) nameEl.textContent = item.name;
                if (priceEl) priceEl.textContent = ((item.price || 0) * item.quantity).toLocaleString('en-US') + ' ر.س';
                if (qtyInput) qtyInput.value = item.quantity;

                if (item.hasImage && item.imageUrl && img) {
                    img.src = item.imageUrl;
                    img.alt = item.name || '';
                    if (fallback) fallback.classList.add('hidden');
                } else {
                    if (img) img.classList.add('hidden');
                    if (fallback) fallback.classList.remove('hidden');
                }

                fragment.appendChild(clone);
            });

            itemsContainer.appendChild(fragment);
        }

        function open() {
            if (!layer || !dialog || !backdrop) return;
            isOpen = true;
            render();
            layer.hidden = false;
            window.requestAnimationFrame(function () {
                backdrop.setAttribute('data-open', 'true');
                dialog.setAttribute('data-open', 'true');
                dialog.focus();
            });
            document.body.classList.add('overflow-hidden');
        }

        function close() {
            if (!layer || !dialog || !backdrop) return;
            isOpen = false;
            backdrop.setAttribute('data-open', 'false');
            dialog.setAttribute('data-open', 'false');
            window.setTimeout(function () {
                layer.hidden = true;
                document.body.classList.remove('overflow-hidden');
            }, 200);
        }

        // Event Delegation on itemsContainer for + / - / remove
        if (itemsContainer) {
            itemsContainer.addEventListener('click', function (e) {
                var plusBtn = e.target.closest('[data-cart-quantity-plus]');
                if (plusBtn) {
                    var pId = Number(plusBtn.getAttribute('data-product-id'));
                    if (pId) updateQuantityRelative(pId, 1);
                    return;
                }

                var minusBtn = e.target.closest('[data-cart-quantity-minus]');
                if (minusBtn) {
                    var mId = Number(minusBtn.getAttribute('data-product-id'));
                    if (mId) updateQuantityRelative(mId, -1);
                    return;
                }

                var removeBtn = e.target.closest('[data-cart-item-remove]');
                if (removeBtn) {
                    var rId = Number(removeBtn.getAttribute('data-product-id'));
                    if (rId) {
                        removeProduct(rId);
                        announce('تم حذف المنتج من السلة');
                    }
                    return;
                }
            });
        }

        // Global drawer click triggers
        document.addEventListener('click', function (e) {
            if (e.target.closest('[data-cart-close]')) {
                e.preventDefault();
                close();
                return;
            }

            if (e.target.closest('[data-cart-trigger], [data-cart-open]')) {
                e.preventDefault();
                open();
                return;
            }

            if (clearBtn && e.target.closest('[data-cart-clear]')) {
                e.preventDefault();
                if (window.confirm('هل تريد بالتأكيد إفراغ سلة المشتريات بالكامل؟')) {
                    clearCart();
                    announce('تم إفراغ السلة');
                }
                return;
            }

            if (copyPhoneBtn && e.target.closest('[data-cart-copy-phone]')) {
                e.preventDefault();
                copyText(getPhoneCopyValue()).then(function (ok) {
                    announce(ok ? 'تم نسخ رقم التواصل' : 'تعذر النسخ تلقائيًا');
                });
                return;
            }
        });

        if (backdrop) {
            backdrop.addEventListener('click', close);
        }

        window.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && isOpen) {
                close();
            }
        });

        return {
            open: open,
            close: close,
            render: render,
            isOpen: function () { return isOpen; }
        };
    }

    // =========================================================================
    // Toast Notification Controller
    // =========================================================================
    function createToastController() {
        var toast = document.querySelector('[data-cart-toast]');
        var dismissTimer = null;
        var hideTimer = null;
        var remainingTime = TOAST_DURATION_MS;
        var timerStartedAt = 0;
        var isHovered = false;

        function hide() {
            if (!toast) return;
            if (dismissTimer) { window.clearTimeout(dismissTimer); dismissTimer = null; }
            toast.setAttribute('data-visible', 'false');
            if (hideTimer) window.clearTimeout(hideTimer);
            hideTimer = window.setTimeout(function () {
                toast.hidden = true;
                hideTimer = null;
            }, 200);
        }

        function scheduleDismiss() {
            if (!toast || toast.hidden || isHovered) return;
            if (dismissTimer) window.clearTimeout(dismissTimer);
            timerStartedAt = Date.now();
            dismissTimer = window.setTimeout(hide, remainingTime);
        }

        function pauseDismiss() {
            if (dismissTimer) {
                remainingTime = Math.max(0, remainingTime - (Date.now() - timerStartedAt));
                window.clearTimeout(dismissTimer);
                dismissTimer = null;
            }
        }

        function show(product) {
            if (!toast) return;
            if (dismissTimer) window.clearTimeout(dismissTimer);
            if (hideTimer) window.clearTimeout(hideTimer);
            remainingTime = TOAST_DURATION_MS;

            var nameEl = toast.querySelector('[data-cart-toast-name]');
            var imgEl = toast.querySelector('[data-cart-toast-image]');

            if (nameEl) nameEl.textContent = product.name || 'تمت إضافة منتج';
            if (imgEl) {
                if (product.imageUrl) {
                    imgEl.src = product.imageUrl;
                    imgEl.classList.remove('hidden');
                } else {
                    imgEl.classList.add('hidden');
                }
            }

            toast.hidden = false;
            window.requestAnimationFrame(function () {
                toast.setAttribute('data-visible', 'true');
                scheduleDismiss();
            });
        }

        if (toast) {
            toast.addEventListener('mouseenter', function () {
                isHovered = true;
                pauseDismiss();
            });
            toast.addEventListener('mouseleave', function () {
                isHovered = false;
                scheduleDismiss();
            });
            toast.addEventListener('click', function (e) {
                if (e.target.closest('[data-cart-toast-close]')) {
                    hide();
                } else if (e.target.closest('[data-cart-toast-view]')) {
                    hide();
                    if (drawerController) drawerController.open();
                }
            });
        }

        return {
            show: show,
            hide: hide
        };
    }

    // =========================================================================
    // Cart CRUD Operations
    // =========================================================================
    function addProduct(product) {
        if (!product || !product.productId) return;
        var pId = Number(product.productId);
        if (!Number.isInteger(pId) || pId <= 0) return;

        var cart = readCart();
        var addQty = parseInt(product.quantity, 10);
        if (isNaN(addQty) || addQty <= 0) addQty = 1;

        var existing = cart.items.find(function (item) { return item.productId === pId; });

        if (existing) {
            existing.quantity = Math.min(MAX_QUANTITY, existing.quantity + addQty);
            if (product.price && (!existing.price || existing.price === 0)) {
                existing.price = parseFloat(product.price) || 0;
            }
        } else {
            var rawPrice = typeof product.price === 'number' ? product.price : parseFloat(product.price);
            cart.items.push({
                productId: pId,
                name: normalizeName(product.name || ('منتج #' + pId)),
                quantity: Math.min(MAX_QUANTITY, addQty),
                price: !isNaN(rawPrice) && rawPrice > 0 ? rawPrice : 0,
                imageUrl: normalizeImageUrl(product.imageUrl),
                hasImage: Boolean(product.hasImage || product.imageUrl)
            });
        }

        saveCart(cart);
        animateCounter();
        dispatchCartChanged(cart, 'add');

        if (drawerController && drawerController.isOpen()) {
            drawerController.render();
        }

        if (toastController) {
            toastController.show({
                name: product.name || 'منتج بحري',
                imageUrl: product.imageUrl || ''
            });
        }
    }

    function setQuantity(productId, quantity) {
        var pId = Number(productId);
        if (!Number.isInteger(pId) || pId <= 0) return;

        var cart = readCart();
        var targetQty = parseInt(quantity, 10);

        if (isNaN(targetQty) || targetQty <= 0) {
            cart.items = cart.items.filter(function (it) { return it.productId !== pId; });
        } else {
            var existing = cart.items.find(function (it) { return it.productId === pId; });
            if (existing) {
                existing.quantity = Math.min(MAX_QUANTITY, targetQty);
            }
        }

        saveCart(cart);
        dispatchCartChanged(cart, 'quantity');
        if (drawerController && drawerController.isOpen()) {
            drawerController.render();
        }
    }

    function updateQuantityRelative(productId, delta) {
        var cart = readCart();
        var item = cart.items.find(function (it) { return it.productId === productId; });
        if (!item) return;
        setQuantity(productId, item.quantity + delta);
    }

    function removeProduct(productId) {
        var pId = Number(productId);
        if (!Number.isInteger(pId) || pId <= 0) return;

        var cart = readCart();
        cart.items = cart.items.filter(function (it) { return it.productId !== pId; });

        saveCart(cart);
        dispatchCartChanged(cart, 'remove');
        if (drawerController && drawerController.isOpen()) {
            drawerController.render();
        }
    }

    function clearCart() {
        var cart = createEmptyCart();
        saveCart(cart);
        dispatchCartChanged(cart, 'clear');
        if (drawerController && drawerController.isOpen()) {
            drawerController.render();
        }
    }

    function handleAddToOrder(event) {
        var button = event.target.closest('[data-add-to-cart], [data-add-to-order], [data-product-card-add-cart]');
        if (!button) return;

        event.preventDefault();

        var productId = Number(button.getAttribute('data-product-id'));
        if (!Number.isInteger(productId) || productId <= 0) return;

        var rawPrice = parseFloat(button.getAttribute('data-product-price'));
        var name = button.getAttribute('data-product-name') || '';
        var imageUrl = button.getAttribute('data-product-image') || '';
        var qty = parseInt(button.getAttribute('data-product-quantity'), 10) || 1;

        // Fallback: If price is missing on button, check closest card
        if (isNaN(rawPrice) || rawPrice <= 0) {
            var card = button.closest('[data-product-card], article');
            if (card) {
                var priceEl = card.querySelector('[data-product-price]');
                if (priceEl) rawPrice = parseFloat(priceEl.getAttribute('data-product-price'));
                if (!name) {
                    var titleEl = card.querySelector('[data-product-title]');
                    if (titleEl) name = titleEl.textContent;
                }
            }
        }

        addProduct({
            productId: productId,
            name: name,
            price: !isNaN(rawPrice) && rawPrice > 0 ? rawPrice : 0,
            imageUrl: imageUrl,
            quantity: qty,
            hasImage: Boolean(imageUrl)
        });

        // Button visual feedback
        var originalText = button.getAttribute('data-btn-original-text') || button.textContent;
        button.setAttribute('data-btn-original-text', originalText);
        var feedbackSpan = button.querySelector('[data-btn-text]') || button;
        feedbackSpan.textContent = 'تمت الإضافة ✓';
        button.classList.add('bg-emerald-600');

        window.setTimeout(function () {
            feedbackSpan.textContent = originalText;
            button.classList.remove('bg-emerald-600');
        }, 1200);
    }

    // =========================================================================
    // Initialization & Public API
    // =========================================================================
    function init() {
        drawerController = createCartDialogController();
        toastController = createToastController();
        updateCounter(readCart());

        document.addEventListener('click', handleAddToOrder);

        // Multi-tab synchronization
        window.addEventListener('storage', function (e) {
            if (e.key === STORAGE_KEY) {
                memoryCart = null; // Invalidate cache
                var updated = readCart();
                updateCounter(updated);
                if (drawerController && drawerController.isOpen()) {
                    drawerController.render();
                }
                dispatchCartChanged(updated, 'storage');
            }
        });

        // BFCache mobile navigation support
        window.addEventListener('pageshow', function () {
            memoryCart = null;
            var updated = readCart();
            updateCounter(updated);
            if (drawerController && drawerController.isOpen()) {
                drawerController.render();
            }
        });
    }

    // Expose Global API for full storefront compatibility
    window.AlAmwajCart = Object.freeze({
        key: STORAGE_KEY,
        getCart: function () { return cloneCart(readCart()); },
        getTotalQuantity: function () { return getTotalQuantity(readCart()); },
        getTotalPrice: function () { return getTotalPrice(readCart()); },
        addProduct: addProduct,
        setQuantity: setQuantity,
        removeProduct: removeProduct,
        clearCart: clearCart,
        open: function () { if (drawerController) drawerController.open(); },
        close: function () { if (drawerController) drawerController.close(); },
        refresh: function () {
            memoryCart = null;
            var cart = readCart();
            updateCounter(cart);
            if (drawerController && drawerController.isOpen()) {
                drawerController.render();
            }
            return cloneCart(cart);
        }
    });

    // Instant counter update without waiting for full DOM parsing
    updateCounter(readCart());

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }

})(window, document);
