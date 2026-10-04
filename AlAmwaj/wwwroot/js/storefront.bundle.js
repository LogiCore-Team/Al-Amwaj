/**
 * Al-Amwaj Marine Storefront — Consolidated Client Bundle
 * Includes: page-loader, cart-state, cart-ui, cart, wishlist, product-card
 */

/* --- START: wwwroot/js/page-loader.js --- */
/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Page Transition Controller
 * Production-ready, ultra-lightweight, mobile-optimized navigation feedback.
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var topBar = null;
    var topBarFill = null;
    var progressTimer = null;
    var failsafeTimer = null;

    function getElements() {
        if (!topBar) topBar = document.getElementById('amwaj-top-bar');
        if (!topBarFill) topBarFill = document.getElementById('amwaj-top-bar-fill');
        return Boolean(topBar && topBarFill);
    }

    function startTopBar() {
        if (!getElements()) return;

        if (progressTimer) clearInterval(progressTimer);
        if (failsafeTimer) clearTimeout(failsafeTimer);

        topBar.style.opacity = '1';
        topBarFill.style.width = '25%';

        var current = 25;
        progressTimer = setInterval(function () {
            if (current < 85) {
                current += 10;
                topBarFill.style.width = current + '%';
            }
        }, 200);

        // Failsafe timeout: hide bar after 7 seconds if navigation stalls or is cancelled
        failsafeTimer = setTimeout(finishTopBar, 7000);
    }

    function finishTopBar() {
        if (!getElements()) return;
        if (progressTimer) { clearInterval(progressTimer); progressTimer = null; }
        if (failsafeTimer) { clearTimeout(failsafeTimer); failsafeTimer = null; }

        topBarFill.style.width = '100%';
        window.setTimeout(function () {
            if (topBar) topBar.style.opacity = '0';
            window.setTimeout(function () {
                if (topBarFill) topBarFill.style.width = '0%';
            }, 200);
        }, 120);
    }

    function shouldIgnoreLink(link, event) {
        if (!link || event.defaultPrevented) return true;
        if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return true;
        if (link.target === '_blank' || link.hasAttribute('download')) return true;

        if (
            link.getAttribute('role') === 'button' ||
            link.closest('[data-no-loader]') ||
            link.closest('[data-cart-trigger]') ||
            link.closest('[data-wishlist-trigger]') ||
            link.closest('[data-filter-trigger]')
        ) {
            return true;
        }

        var href = link.getAttribute('href');
        if (!href || href.startsWith('#') || href.startsWith('javascript:')) return true;

        try {
            var targetUrl = new URL(link.href, window.location.href);
            // Ignore external domains
            if (targetUrl.origin !== window.location.origin) return true;
            // Ignore in-page hash or identical page jumps
            if (targetUrl.pathname === window.location.pathname && targetUrl.search === window.location.search) return true;
            // Ignore non-http protocols (tel:, mailto:, etc.)
            if (targetUrl.protocol !== 'http:' && targetUrl.protocol !== 'https:') return true;
        } catch (_) {
            return true;
        }

        return false;
    }

    function init() {
        document.addEventListener('click', function (e) {
            var link = e.target.closest('a');
            if (shouldIgnoreLink(link, e)) return;
            startTopBar();
        }, false);

        // Handle BFCache navigation (back/forward cache on mobile devices)
        window.addEventListener('pageshow', finishTopBar);
        window.addEventListener('load', finishTopBar);
    }

    window.AmwajLoader = {
        start: startTopBar,
        finish: finishTopBar
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})(window, document);
;
/* --- START: wwwroot/js/components/cart-state.js --- */
(function (window, document) {
    'use strict';

    var STORAGE_KEY = 'al-amwaj:cart:v1';
    var CART_VERSION = 1;
    var MAX_QUANTITY = 99;
    var MAX_NAME_LENGTH = 200;
    var memoryCart = null;

    function createEmptyCart() { return { version: CART_VERSION, items: [] }; }

    function normalizeName(value) {
        return typeof value === 'string' ? value.trim().slice(0, MAX_NAME_LENGTH) : '';
    }

    function normalizeImageUrl(value) {
        if (typeof value !== 'string') return '';
        var candidate = value.trim();
        if (!candidate || candidate.length > 2048) return '';
        try {
            var parsed = new window.URL(candidate, document.baseURI);
            return parsed.protocol === 'http:' || parsed.protocol === 'https:' ? candidate : '';
        } catch (_) { return ''; }
    }

    function normalizeCart(raw) {
        if (!raw || typeof raw !== 'object') return createEmptyCart();
        var items = Array.isArray(raw.items) ? raw.items : [];
        var cleanItems = [];
        var seenIds = Object.create(null);

        items.forEach(function (item) {
            if (!item || typeof item !== 'object') return;
            var productId = Number(item.productId);
            if (!Number.isInteger(productId) || productId <= 0 || seenIds[productId]) return;
            var quantity = parseInt(item.quantity, 10);
            if (isNaN(quantity) || quantity <= 0) quantity = 1;
            var price = typeof item.price === 'number' ? item.price : parseFloat(item.price);
            if (!Number.isFinite(price) || price < 0) price = 0;

            seenIds[productId] = true;
            cleanItems.push({
                productId: productId,
                name: normalizeName(item.name || ('منتج #' + productId)),
                quantity: Math.min(MAX_QUANTITY, quantity),
                price: price,
                imageUrl: normalizeImageUrl(item.imageUrl),
                hasImage: Boolean(item.hasImage || item.imageUrl)
            });
        });
        return { version: CART_VERSION, items: cleanItems };
    }

    function cloneCart(cart) {
        return normalizeCart(JSON.parse(JSON.stringify(cart || createEmptyCart())));
    }

    function read() {
        if (memoryCart !== null) return memoryCart;
        try {
            var stored = window.localStorage.getItem(STORAGE_KEY);
            memoryCart = stored ? normalizeCart(JSON.parse(stored)) : createEmptyCart();
        } catch (_) { memoryCart = createEmptyCart(); }
        return memoryCart;
    }

    function write(cart) {
        memoryCart = normalizeCart(cart);
        try { window.localStorage.setItem(STORAGE_KEY, JSON.stringify(memoryCart)); } catch (_) {}
        return memoryCart;
    }

    function totalQuantity(cart) {
        return normalizeCart(cart).items.reduce(function (sum, item) { return sum + item.quantity; }, 0);
    }

    function totalPrice(cart) {
        return normalizeCart(cart).items.reduce(function (sum, item) {
            return sum + (item.price * item.quantity);
        }, 0);
    }

    function formatAmount(amount) {
        var value = Number(amount);
        return (Number.isFinite(value) ? value : 0).toLocaleString('en-US', { maximumFractionDigits: 2 });
    }

    function buildOrderMessage(cart) {
        var clean = normalizeCart(cart);
        if (!clean.items.length) return '';

        var lines = [
            'السلام عليكم،',
            'أرغب في طلب المنتجات التالية من محلات الأمواج:',
            ''
        ];

        var sym = (window.AlAmwajStoreSettings && window.AlAmwajStoreSettings.currencySymbol) || 'ر.س';

        clean.items.forEach(function (item) {
            var line = '- ' + item.name + ' × ' + item.quantity;
            if (item.price > 0) {
                line += ' — سعر الوحدة: ' + formatAmount(item.price) + ' ' + sym;
                line += ' — الإجمالي: ' + formatAmount(item.price * item.quantity) + ' ' + sym;
            }
            lines.push(line);
        });

        var total = totalPrice(clean);
        if (total > 0) lines.push('', 'الإجمالي: ' + formatAmount(total) + ' ' + sym);
        lines.push('', 'أرجو تأكيد توفر المنتجات وإتمام الطلب.');
        return lines.join('\n');
    }

    window.AlAmwajCartState = Object.freeze({
        key: STORAGE_KEY,
        maxQuantity: MAX_QUANTITY,
        createEmpty: createEmptyCart,
        clone: cloneCart,
        normalizeName: normalizeName,
        normalizeImageUrl: normalizeImageUrl,
        read: read,
        write: write,
        invalidate: function () { memoryCart = null; },
        totalQuantity: totalQuantity,
        totalPrice: totalPrice,
        formatAmount: formatAmount,
        buildOrderMessage: buildOrderMessage
    });
})(window, document);
;
/* --- START: wwwroot/js/components/cart-ui.js --- */
(function (window, document) {
    'use strict';

    var TOAST_DURATION_MS = 4000;
    var CLOSE_TRANSITION_MS = 200;

    function createDrawer(options) {
        var state = options.state;
        var layer = document.querySelector('[data-cart-layer]');
        var dialog = layer && layer.querySelector('[data-cart-dialog]');
        var backdrop = layer && layer.querySelector('[data-cart-backdrop]');
        var itemsContainer = layer && layer.querySelector('[data-cart-items]');
        var emptyState = layer && layer.querySelector('[data-cart-empty]');
        var footer = layer && layer.querySelector('[data-cart-footer]');
        var template = document.querySelector('[data-cart-item-template]');
        var totalAmount = layer && layer.querySelector('[data-cart-total-amount]');
        var whatsappLink = layer && layer.querySelector('[data-cart-whatsapp-link]');
        var clearControls = layer && layer.querySelector('[data-cart-clear-controls]');
        var clearConfirmation = layer && layer.querySelector('[data-cart-clear-confirmation]');
        var liveRegion = layer && layer.querySelector('[data-cart-live]');
        var isOpen = false;
        var closeTimer = null;
        var previousFocus = null;
        var bodyWasLocked = false;

        function announce(message) {
            if (!liveRegion) return;
            liveRegion.textContent = '';
            window.setTimeout(function () { liveRegion.textContent = message; }, 40);
        }

        function setClearConfirmation(visible) {
            if (clearControls) clearControls.hidden = visible;
            if (clearConfirmation) clearConfirmation.hidden = !visible;
        }

        function renderItem(item) {
            var clone = template.content.cloneNode(true);
            var root = clone.querySelector('[data-cart-item]');
            var image = clone.querySelector('[data-cart-item-image]');
            var fallback = clone.querySelector('[data-cart-item-fallback]');
            var name = clone.querySelector('[data-cart-item-name]');
            var unitAmount = clone.querySelector('[data-cart-item-unit-amount]');
            var lineAmount = clone.querySelector('[data-cart-item-total-amount]');
            var quantity = clone.querySelector('[data-cart-item-quantity]');
            var decrement = clone.querySelector('[data-cart-action="decrement"]');
            var increment = clone.querySelector('[data-cart-action="increment"]');

            root.setAttribute('data-product-id', String(item.productId));
            if (name) name.textContent = item.name;
            if (unitAmount) unitAmount.textContent = state.formatAmount(item.price);
            if (lineAmount) lineAmount.textContent = state.formatAmount(item.price * item.quantity);
            if (quantity) quantity.textContent = String(item.quantity);
            if (decrement) decrement.disabled = item.quantity <= 1;
            if (increment) increment.disabled = item.quantity >= state.maxQuantity;

            if (item.hasImage && item.imageUrl && image) {
                image.src = item.imageUrl;
                image.alt = item.name;
                image.hidden = false;
                image.onerror = function () {
                    this.onerror = null;
                    this.src = '/images/amwaj-placeholder.webp';
                };
                if (fallback) fallback.classList.add('hidden');
            } else {
                if (image) {
                    image.src = '/images/amwaj-placeholder.webp';
                    image.alt = item.name || '';
                    image.hidden = false;
                }
                if (fallback) fallback.classList.add('hidden');
            }
            return clone;
        }

        function render() {
            if (!itemsContainer || !template) return;
            var cart = state.read();
            var hasItems = cart.items.length > 0;
            itemsContainer.replaceChildren();
            if (emptyState) {
                emptyState.classList.toggle('hidden', hasItems);
                emptyState.classList.toggle('flex', !hasItems);
            }
            if (footer) footer.hidden = !hasItems;
            setClearConfirmation(false);
            if (totalAmount) totalAmount.textContent = state.formatAmount(state.totalPrice(cart));

            if (whatsappLink) {
                if (hasItems) {
                    var whatsappUrl = options.buildWhatsAppUrl(state.buildOrderMessage(cart));
                    if (whatsappUrl) {
                        whatsappLink.href = whatsappUrl;
                        whatsappLink.removeAttribute('aria-disabled');
                        whatsappLink.classList.remove('pointer-events-none', 'opacity-50');
                    } else {
                        whatsappLink.removeAttribute('href');
                        whatsappLink.setAttribute('aria-disabled', 'true');
                        whatsappLink.classList.add('pointer-events-none', 'opacity-50');
                    }
                } else {
                    whatsappLink.removeAttribute('href');
                    whatsappLink.setAttribute('aria-disabled', 'true');
                    whatsappLink.classList.add('pointer-events-none', 'opacity-50');
                }
            }
            if (!hasItems) return;
            var fragment = document.createDocumentFragment();
            cart.items.forEach(function (item) { fragment.appendChild(renderItem(item)); });
            itemsContainer.appendChild(fragment);
        }

        function open(trigger) {
            if (!layer || !dialog || !backdrop) return;
            if (isOpen) {
                dialog.focus({ preventScroll: true });
                return;
            }
            if (closeTimer !== null) {
                window.clearTimeout(closeTimer);
                closeTimer = null;
            }
            previousFocus = trigger || document.activeElement;
            bodyWasLocked = document.body.classList.contains('overflow-hidden');
            document.body.classList.add('overflow-hidden');
            isOpen = true;
            render();
            layer.hidden = false;
            window.requestAnimationFrame(function () {
                if (!isOpen) return;
                backdrop.setAttribute('data-open', 'true');
                dialog.setAttribute('data-open', 'true');
                dialog.focus({ preventScroll: true });
            });
        }

        function close() {
            if (!layer || !dialog || !backdrop || !isOpen) return;
            isOpen = false;
            backdrop.setAttribute('data-open', 'false');
            dialog.setAttribute('data-open', 'false');
            setClearConfirmation(false);
            closeTimer = window.setTimeout(function () {
                closeTimer = null;
                if (isOpen) return;
                layer.hidden = true;
                if (!bodyWasLocked) document.body.classList.remove('overflow-hidden');
                if (previousFocus && typeof previousFocus.focus === 'function') {
                    previousFocus.focus({ preventScroll: true });
                }
            }, CLOSE_TRANSITION_MS);
        }

        function trapFocus(event) {
            if (!isOpen || event.key !== 'Tab' || !dialog) return;
            var focusable = Array.prototype.slice.call(dialog.querySelectorAll(
                'a[href]:not([aria-disabled="true"]), button:not([disabled]), input:not([disabled]), [tabindex]:not([tabindex="-1"])'
            )).filter(function (element) { return !element.hidden && element.getClientRects().length > 0; });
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

        if (itemsContainer) {
            itemsContainer.addEventListener('click', function (event) {
                var actionButton = event.target.closest('[data-cart-action]');
                var item = event.target.closest('[data-cart-item]');
                if (!actionButton || !item) return;
                var productId = Number(item.getAttribute('data-product-id'));
                var action = actionButton.getAttribute('data-cart-action');
                if (action === 'increment') options.changeQuantity(productId, 1);
                if (action === 'decrement') options.changeQuantity(productId, -1);
                if (action === 'remove') {
                    options.removeProduct(productId);
                    announce('تم حذف المنتج من السلة');
                }
            });
        }

        document.addEventListener('click', function (event) {
            var closeButton = event.target.closest('[data-cart-close]');
            var openButton = event.target.closest('[data-cart-trigger], [data-cart-open]');
            if (closeButton) {
                event.preventDefault();
                close();
            } else if (openButton) {
                event.preventDefault();
                open(openButton);
            } else if (event.target.closest('[data-cart-clear-request]')) {
                event.preventDefault();
                setClearConfirmation(true);
            } else if (event.target.closest('[data-cart-clear-cancel]')) {
                event.preventDefault();
                setClearConfirmation(false);
            } else if (event.target.closest('[data-cart-clear-confirm]')) {
                event.preventDefault();
                options.clearCart();
                announce('تم إفراغ السلة');
            }
        });

        if (backdrop) backdrop.addEventListener('click', close);
        window.addEventListener('keydown', function (event) {
            if (event.key === 'Escape' && isOpen) close();
            else trapFocus(event);
        });
        return { open: open, close: close, render: render, isOpen: function () { return isOpen; } };
    }

    function createToast(options) {
        var toast = document.querySelector('[data-cart-toast]');
        var dismissTimer = null;
        var hideTimer = null;
        var remainingTime = TOAST_DURATION_MS;
        var timerStartedAt = 0;
        var paused = false;

        function hide() {
            if (!toast) return;
            if (dismissTimer) window.clearTimeout(dismissTimer);
            dismissTimer = null;
            toast.setAttribute('data-visible', 'false');
            if (hideTimer) window.clearTimeout(hideTimer);
            hideTimer = window.setTimeout(function () { toast.hidden = true; }, CLOSE_TRANSITION_MS);
        }

        function scheduleDismiss() {
            if (!toast || toast.hidden || paused) return;
            if (dismissTimer) window.clearTimeout(dismissTimer);
            timerStartedAt = Date.now();
            dismissTimer = window.setTimeout(hide, remainingTime);
        }

        function pauseDismiss() {
            paused = true;
            if (!dismissTimer) return;
            remainingTime = Math.max(0, remainingTime - (Date.now() - timerStartedAt));
            window.clearTimeout(dismissTimer);
            dismissTimer = null;
        }

        function resumeDismiss() { paused = false; scheduleDismiss(); }

        function show(product) {
            if (!toast) return;
            if (dismissTimer) window.clearTimeout(dismissTimer);
            if (hideTimer) window.clearTimeout(hideTimer);
            remainingTime = TOAST_DURATION_MS;
            paused = false;
            var name = toast.querySelector('[data-cart-toast-product-name]');
            var image = toast.querySelector('[data-cart-toast-image]');
            if (name) name.textContent = product.name || 'منتج بحري';
            if (image) {
                image.src = product.imageUrl || '/images/amwaj-placeholder.webp';
                image.alt = product.name || '';
                image.hidden = false;
                image.onerror = function () {
                    this.onerror = null;
                    this.src = '/images/amwaj-placeholder.webp';
                };
            }
            toast.hidden = false;
            window.requestAnimationFrame(function () {
                toast.setAttribute('data-visible', 'true');
                scheduleDismiss();
            });
        }

        if (toast) {
            toast.addEventListener('mouseenter', pauseDismiss);
            toast.addEventListener('mouseleave', resumeDismiss);
            toast.addEventListener('focusin', pauseDismiss);
            toast.addEventListener('focusout', resumeDismiss);
            toast.addEventListener('click', function (event) {
                if (event.target.closest('[data-cart-toast-view-cart]')) {
                    hide();
                    options.openCart(event.target);
                }
            });
        }
        return { show: show, hide: hide };
    }

    window.AlAmwajCartUi = Object.freeze({ createDrawer: createDrawer, createToast: createToast });
})(window, document);
;
/* --- START: wwwroot/js/cart.js --- */
(function (window, document) {
    'use strict';

    var state = window.AlAmwajCartState;
    var ui = window.AlAmwajCartUi;
    if (!state || !ui) return;

    var CART_CHANGED_EVENT = 'al-amwaj:cart-changed';
    var counterFeedbackTimer = null;
    var feedbackTimers = new window.WeakMap();
    var drawer = null;
    var toast = null;

    function getWhatsAppNumber() {
        var layer = document.querySelector('[data-cart-whatsapp-number]');
        return (layer && layer.getAttribute('data-cart-whatsapp-number')) || '';
    }

    function buildWhatsAppUrl(message) {
        var phone = getWhatsAppNumber();
        if (!phone || !message) return '';
        return 'https://wa.me/' + phone + '?text=' + encodeURIComponent(message);
    }

    function updateCounter(cart) {
        var count = state.totalQuantity(cart);
        var display = count > 99 ? '99+' : String(count);
        document.querySelectorAll('[data-cart-count]').forEach(function (badge) {
            var value = badge.querySelector('bdi') || badge;
            value.textContent = display;
            badge.hidden = count === 0;
            badge.setAttribute('aria-label', count === 0 ? 'السلة فارغة' : 'عدد المنتجات في السلة: ' + count);
        });
        var headerCount = document.querySelector('[data-cart-header-count]');
        if (headerCount) headerCount.textContent = String(count);
    }

    function animateCounter() {
        var badges = document.querySelectorAll('[data-cart-count]');
        if (!badges.length) return;
        if (counterFeedbackTimer) window.clearTimeout(counterFeedbackTimer);
        badges.forEach(function (badge) { badge.removeAttribute('data-cart-counter-active'); });
        window.requestAnimationFrame(function () {
            badges.forEach(function (badge) { badge.setAttribute('data-cart-counter-active', 'true'); });
            counterFeedbackTimer = window.setTimeout(function () {
                badges.forEach(function (badge) { badge.removeAttribute('data-cart-counter-active'); });
            }, 200);
        });
    }

    function dispatchChanged(cart, source) {
        window.dispatchEvent(new window.CustomEvent(CART_CHANGED_EVENT, {
            detail: { cart: state.clone(cart), source: source }
        }));
    }

    function commit(cart, source, animate) {
        var clean = state.write(cart);
        updateCounter(clean);
        if (animate) animateCounter();
        dispatchChanged(clean, source);
        if (drawer && drawer.isOpen()) drawer.render();
        return clean;
    }

    function addProduct(product) {
        if (!product) return;
        var productId = Number(product.productId);
        if (!Number.isInteger(productId) || productId <= 0) return;
        var cart = state.read();
        var quantity = parseInt(product.quantity, 10);
        if (isNaN(quantity) || quantity <= 0) quantity = 1;
        var price = typeof product.price === 'number' ? product.price : parseFloat(product.price);
        if (!Number.isFinite(price) || price < 0) price = 0;
        var existing = cart.items.find(function (item) { return item.productId === productId; });

        if (existing) {
            existing.quantity = Math.min(state.maxQuantity, existing.quantity + quantity);
            if (price > 0) existing.price = price;
        } else {
            cart.items.push({
                productId: productId,
                name: state.normalizeName(product.name || ('منتج #' + productId)),
                quantity: Math.min(state.maxQuantity, quantity),
                price: price,
                imageUrl: state.normalizeImageUrl(product.imageUrl),
                hasImage: Boolean(product.hasImage || product.imageUrl)
            });
        }
        commit(cart, 'add', true);
        if (toast) toast.show(product);
    }

    function setQuantity(productId, quantity) {
        var id = Number(productId);
        if (!Number.isInteger(id) || id <= 0) return;
        var cart = state.read();
        var target = parseInt(quantity, 10);
        var item = cart.items.find(function (candidate) { return candidate.productId === id; });
        if (!item) return;
        if (isNaN(target) || target <= 0) {
            cart.items = cart.items.filter(function (candidate) { return candidate.productId !== id; });
        } else {
            item.quantity = Math.min(state.maxQuantity, target);
        }
        commit(cart, 'quantity', false);
    }

    function changeQuantity(productId, delta) {
        var item = state.read().items.find(function (candidate) {
            return candidate.productId === Number(productId);
        });
        if (item) setQuantity(item.productId, item.quantity + delta);
    }

    function removeProduct(productId) {
        var id = Number(productId);
        if (!Number.isInteger(id) || id <= 0) return;
        var cart = state.read();
        cart.items = cart.items.filter(function (item) { return item.productId !== id; });
        commit(cart, 'remove', false);
    }

    function clearCart() {
        commit(state.createEmpty(), 'clear', false);
    }

    function showButtonFeedback(button) {
        var label = button.querySelector('[data-add-to-order-label]');
        var success = button.querySelector('[data-add-to-order-success]');
        var previousTimer = feedbackTimers.get(button);
        if (previousTimer) window.clearTimeout(previousTimer);
        button.setAttribute('data-cart-feedback-active', 'true');
        if (label) label.classList.replace('opacity-100', 'opacity-0');
        if (success) success.classList.replace('opacity-0', 'opacity-100');
        var timer = window.setTimeout(function () {
            button.removeAttribute('data-cart-feedback-active');
            if (label) label.classList.replace('opacity-0', 'opacity-100');
            if (success) success.classList.replace('opacity-100', 'opacity-0');
            feedbackTimers.delete(button);
        }, 1200);
        feedbackTimers.set(button, timer);
    }

    function handleAddClick(event) {
        var button = event.target.closest('[data-add-to-cart], [data-add-to-order], [data-product-card-add-cart]');
        if (!button || button.disabled || button.getAttribute('aria-disabled') === 'true') return;
        event.preventDefault();
        var card = button.closest('[data-product-card], [data-yq-product-card], article');
        var productId = Number(button.getAttribute('data-product-id') ||
            (card && (card.getAttribute('data-product-id') || card.getAttribute('data-current-product-id'))));
        if (!Number.isInteger(productId) || productId <= 0) return;
        var price = parseFloat(button.getAttribute('data-product-price') ||
            (card && (card.getAttribute('data-product-price') || card.getAttribute('data-current-product-price'))));
        var name = button.getAttribute('data-product-name') ||
            (card && (card.getAttribute('data-product-name') || card.getAttribute('data-current-product-name'))) || '';
        var imageUrl = button.getAttribute('data-product-image-url') ||
            (card && card.getAttribute('data-product-image-url')) || '';
        var quantity = parseInt(button.getAttribute('data-product-quantity') ||
            (card && card.getAttribute('data-product-quantity')), 10) || 1;
        var hasImage = (button.getAttribute('data-product-has-image') ||
            (card && card.getAttribute('data-product-has-image'))) === 'true';

        addProduct({
            productId: productId,
            name: name,
            price: Number.isFinite(price) && price > 0 ? price : 0,
            imageUrl: imageUrl,
            quantity: quantity,
            hasImage: hasImage
        });
        showButtonFeedback(button);
    }

    function refreshFromStorage(source) {
        state.invalidate();
        var cart = state.read();
        updateCounter(cart);
        if (drawer && drawer.isOpen()) drawer.render();
        if (source) dispatchChanged(cart, source);
        return state.clone(cart);
    }

    function init() {
        drawer = ui.createDrawer({
            state: state,
            buildWhatsAppUrl: buildWhatsAppUrl,
            changeQuantity: changeQuantity,
            removeProduct: removeProduct,
            clearCart: clearCart
        });
        toast = ui.createToast({ openCart: function (trigger) { drawer.open(trigger); } });
        updateCounter(state.read());
        document.addEventListener('click', handleAddClick);
        window.addEventListener('storage', function (event) {
            if (event.key === state.key) refreshFromStorage('storage');
        });
        window.addEventListener('pageshow', function () { refreshFromStorage(); });
    }

    window.AlAmwajCart = Object.freeze({
        key: state.key,
        getCart: function () { return state.clone(state.read()); },
        getTotalQuantity: function () { return state.totalQuantity(state.read()); },
        getTotalPrice: function () { return state.totalPrice(state.read()); },
        addProduct: addProduct,
        setQuantity: setQuantity,
        removeProduct: removeProduct,
        clearCart: clearCart,
        open: function () { if (drawer) drawer.open(); },
        close: function () { if (drawer) drawer.close(); },
        refresh: function () { return refreshFromStorage(); }
    });

    updateCounter(state.read());
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init, { once: true });
    else init();
})(window, document);
;
/* --- START: wwwroot/js/wishlist.js --- */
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
;
/* --- START: wwwroot/js/components/product-card.js --- */
/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Product Card Component Engine
 * High-performance, mobile-optimized component handling:
 *  1. Wishlist Button sync & toggling via Event Delegation
 *  2. Hover Image Cycling (Strictly enabled for desktop pointer devices only,
 *     with zero background image preloading bandwidth waste on mobile)
 * =========================================================================
 */
(function (window, document) {
  'use strict';

  var canHover = typeof window.matchMedia === 'function' &&
    window.matchMedia('(hover: hover) and (pointer: fine)').matches;

  // Visual state controller for heart button
  function setButtonState(btn, isFav, animate) {
    var icon = btn.querySelector('[data-wishlist-icon]');
    var label = btn.querySelector('[data-wishlist-label]');

    if (isFav) {
      btn.classList.add('text-red-500');
      btn.classList.remove('text-slate-400', 'text-slate-500', 'text-[#0A2A50]');
      if (icon) {
        icon.setAttribute('fill', '#EF4444');
        icon.style.stroke = '#EF4444';
        icon.style.color = '#EF4444';
      }
      btn.setAttribute('aria-label', 'إزالة من المفضلة');
      btn.setAttribute('title', 'إزالة من المفضلة');
      if (label) label.textContent = 'في المفضلة';
    } else {
      btn.classList.remove('text-red-500');
      if (btn.hasAttribute('data-detail-wishlist')) {
        btn.classList.add('text-[#0A2A50]');
      } else {
        btn.classList.add('text-slate-400');
      }
      if (icon) {
        icon.setAttribute('fill', 'none');
        icon.style.stroke = '';
        icon.style.color = '';
      }
      btn.setAttribute('aria-label', 'إضافة للمفضلة');
      btn.setAttribute('title', 'إضافة للمفضلة');
      if (label) label.textContent = 'إضافة للمفضلة';
    }

    if (animate && icon) {
      icon.style.transform = 'scale(1.35)';
      window.setTimeout(function () {
        icon.style.transform = 'scale(1)';
      }, 180);
    }
  }

  // Fast single-pass read of all favorite IDs into a Set
  function getFavoriteIdsSet() {
    if (window.AlAmwajWishlist && typeof window.AlAmwajWishlist.getItems === 'function') {
      try {
        var items = window.AlAmwajWishlist.getItems();
        return new Set(items.map(function (it) { return Number(it.id); }));
      } catch (_) {}
    }

    try {
      var raw = localStorage.getItem('alamwaj:wishlist:v1');
      if (raw) {
        var parsed = JSON.parse(raw);
        if (Array.isArray(parsed)) {
          return new Set(parsed.map(function (it) { return Number(it.id); }));
        }
      }
    } catch (_) {}

    return new Set();
  }

  function getButtonProductId(btn) {
    var id = parseInt(btn.getAttribute('data-product-id'), 10);
    if (id) return id;
    var card = btn.closest('[data-product-card]');
    if (card) {
      return parseInt(card.getAttribute('data-product-id'), 10) || 0;
    }
    return 0;
  }

  // Instant O(1) sync of all wishlist buttons currently in DOM
  function syncAllWishlistButtons() {
    var buttons = document.querySelectorAll('[data-wishlist-btn]');
    if (!buttons.length) return;

    var favSet = getFavoriteIdsSet();
    buttons.forEach(function (btn) {
      var id = getButtonProductId(btn);
      if (!id) return;
      var isFav = favSet.has(id);
      setButtonState(btn, isFav, false);
    });
  }

  // Wishlist click handler via Event Delegation
  function handleWishlistClick(e) {
    var btn = e.target.closest('[data-wishlist-btn]');
    if (!btn) return;

    e.preventDefault();
    e.stopPropagation();

    var id = getButtonProductId(btn);
    if (!id) return;

    var card = btn.closest('[data-product-card]');
    var name = btn.getAttribute('data-product-name') ||
      (card && card.getAttribute('data-product-name')) || '';
    var price = parseFloat(btn.getAttribute('data-product-price') ||
      (card && card.getAttribute('data-product-price'))) || 0;
    var imageUrl = btn.getAttribute('data-product-image-url') ||
      (card && card.getAttribute('data-product-image-url')) || '';
    var hasImage = (btn.getAttribute('data-product-has-image') ||
      (card && card.getAttribute('data-product-has-image'))) === 'true';

    // Fallback if missing
    if (!name && card) {
      var addBtn = card.querySelector('[data-add-to-order], [data-add-to-cart]');
      if (addBtn) {
        name = addBtn.getAttribute('data-product-name') || '';
        price = parseFloat(addBtn.getAttribute('data-product-price')) || price;
        imageUrl = addBtn.getAttribute('data-product-image-url') || imageUrl;
        hasImage = addBtn.getAttribute('data-product-has-image') === 'true';
      }
    }

    if (window.AlAmwajWishlist && typeof window.AlAmwajWishlist.toggleItem === 'function') {
      var isNowFav = window.AlAmwajWishlist.toggleItem({
        id: id,
        name: name,
        price: price,
        imageUrl: imageUrl,
        hasImage: hasImage
      });

      // Animate and update all identical product buttons on page
      document.querySelectorAll('[data-wishlist-btn]').forEach(function (b) {
        if (getButtonProductId(b) === id) {
          setButtonState(b, isNowFav, true);
        }
      });
    }
  }

  // =========================================================================
  // Desktop-Only Image Hover Cycling (Just-In-Time, Zero Mobile Preload)
  // =========================================================================
  function parseImages(el) {
    try {
      var attr = el.getAttribute('data-product-images');
      if (!attr) return [];
      var parsed = JSON.parse(attr);
      return Array.isArray(parsed) ? parsed : [];
    } catch (_) {
      return [];
    }
  }

  function swapImage(img, newSrc) {
    if (!img || !newSrc || img.src === newSrc) return;
    img.style.opacity = '0.35';
    var temp = new Image();
    temp.onload = function () {
      img.src = newSrc;
      img.style.opacity = '1';
    };
    temp.onerror = function () {
      img.style.opacity = '1';
    };
    temp.src = newSrc;
  }

  function initImageCycling() {
    // Strictly disable on touch / mobile devices to eliminate bandwidth waste
    if (!canHover) return;

    var cards = document.querySelectorAll('[data-product-card]');
    cards.forEach(function (card) {
      if (card.dataset.cyclingAttached) return;
      card.dataset.cyclingAttached = 'true';

      var urls = parseImages(card);
      if (!urls.length) {
        var area = card.querySelector('[data-product-image-area]');
        if (area) urls = parseImages(area);
      }

      if (urls.length < 2) return;

      var img = card.querySelector('[data-product-main-image]');
      if (!img) return;

      var originalSrc = img.src || urls[0];
      var timerId = null;

      card.addEventListener('mouseenter', function () {
        swapImage(img, urls[1]);
        if (urls.length > 2) {
          timerId = window.setTimeout(function () {
            swapImage(img, urls[2]);
          }, 4500);
        }
      });

      card.addEventListener('mouseleave', function () {
        if (timerId) {
          window.clearTimeout(timerId);
          timerId = null;
        }
        swapImage(img, originalSrc);
      });
    });
  }

  function initAll() {
    syncAllWishlistButtons();
    initImageCycling();
  }

  // Wire event delegation on document for all wishlist buttons
  document.addEventListener('click', handleWishlistClick);

  // Sync state on external events & browser navigation
  window.addEventListener('al-amwaj:wishlist-changed', syncAllWishlistButtons);
  window.addEventListener('storage', syncAllWishlistButtons);
  window.addEventListener('pageshow', syncAllWishlistButtons);

  // Expose global init helper
  window.initProductCards = initAll;

  // Immediate sync on load
  syncAllWishlistButtons();

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initAll);
  } else {
    initAll();
  }
})(window, document);
;
