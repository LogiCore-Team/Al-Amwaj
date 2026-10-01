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
