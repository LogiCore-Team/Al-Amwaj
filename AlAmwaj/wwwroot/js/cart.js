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
