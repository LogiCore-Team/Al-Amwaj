(function (window, document) {
    'use strict';

    var STORAGE_KEY = 'al-amwaj:cart:v1';
    var CART_VERSION = 1;
    var MAX_QUANTITY = 99;
    var MAX_NAME_LENGTH = 200;
    var MAX_IMAGE_URL_LENGTH = 2048;
    var CART_CHANGED_EVENT = 'al-amwaj:cart-changed';
    var CART_OPEN_REQUESTED_EVENT = 'al-amwaj:cart-open-requested';
    var BUTTON_FEEDBACK_DURATION_MS = 1200;
    var COUNTER_FEEDBACK_DURATION_MS = 200;
    var TOAST_DURATION_MS = 4000;
    var CART_TRANSITION_DURATION_MS = 200;
    var TOAST_TRANSITION_DURATION_MS = 200;
    function getWhatsAppNumber() {
        var el = document.querySelector('[data-cart-whatsapp-number]');
        return (el && el.getAttribute('data-cart-whatsapp-number')) || '967777050905';
    }
    function getPhoneCopyValue() {
        var el = document.querySelector('[data-cart-copy-phone]');
        return (el && el.getAttribute('data-copy-value')) || ('+' + getWhatsAppNumber());
    }
    var MAX_PRACTICAL_WHATSAPP_URL_LENGTH = 8000;
    var PRODUCT_NAME_BATCH_SIZE = 6;
    var persistentStorageAvailable = true;
    var currentCart = createEmptyCart();
    var buttonFeedbackTimers = new window.WeakMap();
    var counterFeedbackTimer = null;
    var counterFeedbackVersion = 0;
    var toastController = null;
    var cartDialogController = null;
    var productNameRefreshPromise = null;
    var reducedMotion = typeof window.matchMedia === 'function'
        ? window.matchMedia('(prefers-reduced-motion: reduce)')
        : { matches: false };

    function requestFrame(callback) {
        if (typeof window.requestAnimationFrame === 'function') {
            window.requestAnimationFrame(callback);
        } else {
            window.setTimeout(callback, 0);
        }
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
            items: cart.items.map(function (item) {
                var clone = {
                    productId: item.productId,
                    name: item.name,
                    quantity: item.quantity,
                    price: typeof item.price === 'number' ? item.price : 0,
                    hasImage: Boolean(item.hasImage)
                };
                if (item.imageUrl) {
                    clone.imageUrl = item.imageUrl;
                }
                return clone;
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
        if (!candidate || candidate.length > MAX_IMAGE_URL_LENGTH) return '';

        try {
            var parsed = new window.URL(candidate, document.baseURI);
            if (parsed.protocol !== 'http:' && parsed.protocol !== 'https:') return '';
            return candidate;
        } catch (error) {
            return '';
        }
    }

    function normalizeProductName(value) {
        if (typeof value !== 'string') return '';

        return value
            .replace(/[\r\n\u2028\u2029]+/g, ' ')
            .replace(/[\u0000-\u001F\u007F-\u009F]/g, '')
            .replace(/[\u202A-\u202E\u2066-\u2069]/g, '')
            .replace(/\s+/g, ' ')
            .trim();
    }

    function buildOrderMessage(cart) {
        var normalizedCart = normalizeCart(cart);
        if (!normalizedCart.items.length) return '';

        var totalAmount = 0;
        var lines = [
            'السلام عليكم، أرغب في تأكيد طلبي من محلات الأمواج لمعدات الصيد البحرية:',
            ''
        ];

        normalizedCart.items.forEach(function (item, index) {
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

    function isWhatsAppUrlPractical(url) {
        return typeof url === 'string' && url.length <= MAX_PRACTICAL_WHATSAPP_URL_LENGTH;
    }

    function copyText(value) {
        if (!window.navigator || !window.navigator.clipboard ||
            typeof window.navigator.clipboard.writeText !== 'function') {
            return window.Promise.resolve(false);
        }

        return window.navigator.clipboard.writeText(value).then(function () {
            return true;
        }, function () {
            return false;
        });
    }

    function normalizeCart(value) {
        if (!value || typeof value !== 'object' || Array.isArray(value)) {
            return createEmptyCart();
        }

        if (value.version !== CART_VERSION || !Array.isArray(value.items)) {
            return createEmptyCart();
        }

        var normalizedItems = [];
        var itemByProductId = Object.create(null);

        value.items.forEach(function (item) {
            if (!item || typeof item !== 'object' || Array.isArray(item)) return;
            if (!Number.isInteger(item.productId) || item.productId <= 0) return;
            if (!Number.isInteger(item.quantity) || item.quantity < 1 || item.quantity > MAX_QUANTITY) return;

            var name = normalizeName(item.name);
            if (!name) return;

            var price = typeof item.price === 'number' && !isNaN(item.price) && item.price >= 0 ? item.price : 0;
            var hasImage = Boolean(item.hasImage);

            var existingItem = itemByProductId[item.productId];
            if (existingItem) {
                existingItem.quantity = Math.min(MAX_QUANTITY, existingItem.quantity + item.quantity);
                if (price > 0 && (!existingItem.price || existingItem.price === 0)) {
                    existingItem.price = price;
                }
                if (hasImage) {
                    existingItem.hasImage = true;
                }
                return;
            }

            var normalizedItem = {
                productId: item.productId,
                name: name,
                quantity: item.quantity,
                price: price,
                hasImage: hasImage
            };
            var imageUrl = normalizeImageUrl(item.imageUrl);

            if (imageUrl) {
                normalizedItem.imageUrl = imageUrl;
            }

            normalizedItems.push(normalizedItem);
            itemByProductId[item.productId] = normalizedItem;
        });

        return {
            version: CART_VERSION,
            items: normalizedItems
        };
    }

    function parseStoredCart(rawValue) {
        if (typeof rawValue !== 'string' || !rawValue.trim()) {
            return createEmptyCart();
        }

        try {
            return normalizeCart(JSON.parse(rawValue));
        } catch (error) {
            return createEmptyCart();
        }
    }

    function readCart() {
        if (!persistentStorageAvailable) {
            return cloneCart(currentCart);
        }

        try {
            currentCart = parseStoredCart(window.localStorage.getItem(STORAGE_KEY));
        } catch (error) {
            persistentStorageAvailable = false;
        }

        return cloneCart(currentCart);
    }

    function saveCart(cart) {
        currentCart = normalizeCart(cart);

        if (persistentStorageAvailable) {
            try {
                window.localStorage.setItem(STORAGE_KEY, JSON.stringify(currentCart));
            } catch (error) {
                persistentStorageAvailable = false;
            }
        }

        return cloneCart(currentCart);
    }

    function getProductNameRefreshUrl() {
        var layer = document.querySelector('[data-cart-layer]');
        return layer ? layer.getAttribute('data-cart-product-refresh-url') || '' : '';
    }

    function fetchCurrentProductNames(endpoint, productIds) {
        var url;

        try {
            url = new window.URL(endpoint, document.baseURI);
        } catch (error) {
            return window.Promise.reject(error);
        }

        productIds.forEach(function (productId) {
            url.searchParams.append('ids', String(productId));
        });

        return window.fetch(url.toString(), {
            method: 'GET',
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        }).then(function (response) {
            if (!response.ok) throw new Error('Product refresh failed.');
            return response.text();
        }).then(function (markup) {
            var parsedDocument = new window.DOMParser().parseFromString(markup, 'text/html');
            var productsData = Object.create(null);

            parsedDocument.querySelectorAll('[data-current-product-id]').forEach(function (element) {
                var productId = Number(element.getAttribute('data-current-product-id'));
                var name = normalizeName(element.getAttribute('data-current-product-name') || '');
                var rawPrice = parseFloat(element.getAttribute('data-current-product-price'));

                if (Number.isInteger(productId) && productId > 0) {
                    productsData[productId] = {
                        name: name,
                        price: (!isNaN(rawPrice) && rawPrice > 0) ? rawPrice : null
                    };
                }
            });

            return productsData;
        });
    }

    function refreshProductNames() {
        if (productNameRefreshPromise) return productNameRefreshPromise;

        var endpoint = getProductNameRefreshUrl();
        var cart = readCart();
        if (!endpoint || !cart.items.length || typeof window.fetch !== 'function' || typeof window.DOMParser !== 'function') {
            return window.Promise.resolve(cloneCart(cart));
        }

        var batches = [];
        for (var index = 0; index < cart.items.length; index += PRODUCT_NAME_BATCH_SIZE) {
            batches.push(cart.items.slice(index, index + PRODUCT_NAME_BATCH_SIZE).map(function (item) {
                return item.productId;
            }));
        }

        productNameRefreshPromise = window.Promise.all(batches.map(function (batch) {
            return fetchCurrentProductNames(endpoint, batch);
        })).then(function (batchResults) {
            var currentProducts = Object.create(null);
            batchResults.forEach(function (batchData) {
                Object.keys(batchData).forEach(function (productId) {
                    currentProducts[productId] = batchData[productId];
                });
            });

            var latestCart = readCart();
            var changed = false;
            latestCart.items.forEach(function (item) {
                var info = currentProducts[item.productId];
                if (info) {
                    if (info.name && item.name !== info.name) {
                        item.name = info.name;
                        changed = true;
                    }
                    if (info.price && (!item.price || item.price === 0)) {
                        item.price = info.price;
                        changed = true;
                    }
                }
            });

            if (!changed) return cloneCart(latestCart);

            var savedCart = saveCart(latestCart);
            dispatchCartChanged(savedCart, 'product-sync');
            return cloneCart(savedCart);
        }).catch(function () {
            return cloneCart(readCart());
        }).then(function (result) {
            productNameRefreshPromise = null;
            return result;
        }, function (error) {
            productNameRefreshPromise = null;
            throw error;
        });

        return productNameRefreshPromise;
    }

    function getTotalQuantity(cart) {
        return cart.items.reduce(function (total, item) {
            return total + item.quantity;
        }, 0);
    }

    function updateCounter(cart) {
        var totalQuantity = getTotalQuantity(cart);
        var countElements = document.querySelectorAll('[data-cart-count]');
        var countLabel = document.getElementById('storefront-cart-count-label');

        countElements.forEach(function (countElement) {
            var maxDisplay = countElement.getAttribute('data-max-display') || '99+';
            var visibleCount = totalQuantity > 99 ? maxDisplay : String(totalQuantity);
            var countValue = countElement.querySelector('bdi');

            if (countValue) {
                countValue.textContent = visibleCount;
            } else {
                countElement.textContent = visibleCount;
            }
        });

        if (countLabel) {
            countLabel.textContent = 'عدد العناصر في قائمة الطلبات: ' + totalQuantity;
        }
    }

    function animateCounter() {
        if (reducedMotion.matches) return;

        var countElements = document.querySelectorAll('[data-cart-count]');
        if (!countElements.length) return;

        counterFeedbackVersion += 1;
        var feedbackVersion = counterFeedbackVersion;

        if (counterFeedbackTimer !== null) {
            window.clearTimeout(counterFeedbackTimer);
            counterFeedbackTimer = null;
        }

        countElements.forEach(function (countElement) {
            countElement.removeAttribute('data-cart-counter-active');
        });
        requestFrame(function () {
            if (feedbackVersion !== counterFeedbackVersion) return;

            countElements.forEach(function (countElement) {
                countElement.setAttribute('data-cart-counter-active', 'true');
            });
            counterFeedbackTimer = window.setTimeout(function () {
                if (feedbackVersion !== counterFeedbackVersion) return;

                countElements.forEach(function (countElement) {
                    countElement.removeAttribute('data-cart-counter-active');
                });
                counterFeedbackTimer = null;
            }, COUNTER_FEEDBACK_DURATION_MS);
        });
    }

    function restoreButton(button) {
        var originalLabel = button.getAttribute('data-cart-original-aria-label');
        var normalContent = button.querySelector('[data-add-to-order-label]');
        var successContent = button.querySelector('[data-add-to-order-success]');

        button.removeAttribute('data-cart-feedback-active');
        button.removeAttribute('data-cart-original-aria-label');

        if (originalLabel) {
            button.setAttribute('aria-label', originalLabel);
        }

        if (normalContent) {
            normalContent.classList.remove('opacity-0');
            normalContent.classList.add('opacity-100');
        }

        if (successContent) {
            var labelSpan = successContent.querySelector('span:last-child');
            if (labelSpan) {
                labelSpan.textContent = 'تمت الإضافة بنجاح ✓';
            }
            successContent.classList.remove('opacity-100');
            successContent.classList.add('opacity-0');
        }

        buttonFeedbackTimers.delete(button);
    }

    function showButtonSuccess(button, productName) {
        if (button.getAttribute('data-cart-feedback-active') === 'true') return;

        var normalContent = button.querySelector('[data-add-to-order-label]');
        var successContent = button.querySelector('[data-add-to-order-success]');
        var originalLabel = button.getAttribute('aria-label') || '';

        button.setAttribute('data-cart-original-aria-label', originalLabel);
        button.setAttribute('data-cart-feedback-active', 'true');
        button.setAttribute('aria-label', 'تمت إضافة ' + productName + ' إلى السلة');

        if (normalContent) {
            normalContent.classList.remove('opacity-100');
            normalContent.classList.add('opacity-0');
        }

        if (successContent) {
            var labelSpan = successContent.querySelector('span:last-child');
            var rawQty = parseInt(button.getAttribute('data-product-quantity'), 10);
            if (labelSpan && !isNaN(rawQty) && rawQty > 1) {
                labelSpan.textContent = 'تمت إضافة ' + rawQty + ' قطع بنجاح ✓';
            } else if (labelSpan) {
                labelSpan.textContent = 'تمت الإضافة بنجاح ✓';
            }
            successContent.classList.remove('opacity-0');
            successContent.classList.add('opacity-100');
        }

        var timer = window.setTimeout(function () {
            restoreButton(button);
        }, BUTTON_FEEDBACK_DURATION_MS);
        buttonFeedbackTimers.set(button, timer);
    }

    function createToastController() {
        var toast = document.querySelector('[data-cart-toast]');
        if (!toast) {
            return {
                show: function () {},
                hide: function () {}
            };
        }

        var image = toast.querySelector('[data-cart-toast-image]');
        var productName = toast.querySelector('[data-cart-toast-product-name]');
        var viewCartButton = toast.querySelector('[data-cart-toast-view-cart]');
        var fallbackImageUrl = image ? image.getAttribute('data-fallback-src') || '' : '';
        var dismissTimer = null;
        var hideTimer = null;
        var remainingTime = TOAST_DURATION_MS;
        var timerStartedAt = 0;
        var isHovered = false;
        var hasFocus = false;

        function clearDismissTimer() {
            if (dismissTimer !== null) {
                window.clearTimeout(dismissTimer);
                dismissTimer = null;
            }
        }

        function clearHideTimer() {
            if (hideTimer !== null) {
                window.clearTimeout(hideTimer);
                hideTimer = null;
            }
        }

        function clearContent() {
            if (productName) productName.textContent = '';
            if (image) image.setAttribute('src', fallbackImageUrl);
        }

        function hide() {
            clearDismissTimer();
            toast.setAttribute('data-visible', 'false');

            clearHideTimer();
            hideTimer = window.setTimeout(function () {
                toast.hidden = true;
                clearContent();
                hideTimer = null;
            }, reducedMotion.matches ? 0 : TOAST_TRANSITION_DURATION_MS);
        }

        function scheduleDismiss() {
            clearDismissTimer();
            if (toast.hidden || isHovered || hasFocus) return;

            if (remainingTime <= 0) {
                hide();
                return;
            }

            timerStartedAt = Date.now();
            dismissTimer = window.setTimeout(hide, remainingTime);
        }

        function pauseDismiss() {
            if (dismissTimer === null) return;

            remainingTime = Math.max(0, remainingTime - (Date.now() - timerStartedAt));
            clearDismissTimer();
        }

        function show(product) {
            clearDismissTimer();
            clearHideTimer();
            remainingTime = TOAST_DURATION_MS;

            if (productName) productName.textContent = product.name;
            if (image) image.setAttribute('src', product.imageUrl || fallbackImageUrl);

            toast.hidden = false;
            requestFrame(function () {
                toast.setAttribute('data-visible', 'true');
                scheduleDismiss();
            });
        }

        toast.addEventListener('mouseenter', function () {
            isHovered = true;
            pauseDismiss();
        });

        toast.addEventListener('mouseleave', function () {
            isHovered = false;
            if (!hasFocus) scheduleDismiss();
        });

        toast.addEventListener('focusin', function () {
            hasFocus = true;
            pauseDismiss();
        });

        toast.addEventListener('focusout', function (event) {
            if (event.relatedTarget && toast.contains(event.relatedTarget)) return;
            hasFocus = false;
            if (!isHovered) scheduleDismiss();
        });

        if (image) {
            image.addEventListener('error', function () {
                if (fallbackImageUrl && image.getAttribute('src') !== fallbackImageUrl) {
                    image.setAttribute('src', fallbackImageUrl);
                }
            });
        }

        if (viewCartButton) {
            viewCartButton.addEventListener('click', function () {
                document.dispatchEvent(new window.CustomEvent(CART_OPEN_REQUESTED_EVENT, {
                    detail: { source: 'toast' }
                }));
            });
        }

        return {
            show: show,
            hide: hide
        };
    }

    function createCartDialogController() {
        var layer = document.querySelector('[data-cart-layer]');
        var dialog = document.querySelector('[data-cart-dialog]');
        var backdrop = document.querySelector('[data-cart-backdrop]');
        var closeButton = document.querySelector('[data-cart-close]');
        var headerTrigger = document.querySelector('[data-cart-trigger]');
        var itemsList = document.querySelector('[data-cart-items]');
        var itemTemplate = document.querySelector('[data-cart-item-template]');
        var emptyState = document.querySelector('[data-cart-empty]');
        var browseProducts = document.querySelector('[data-cart-browse-products]');
        var footer = document.querySelector('[data-cart-footer]');
        var orderActions = document.querySelector('[data-cart-order-actions]');
        var whatsappLink = document.querySelector('[data-cart-whatsapp-link]');
        var copyPhoneButton = document.querySelector('[data-cart-copy-phone]');
        var orderFallback = document.querySelector('[data-cart-order-fallback]');
        var orderText = document.querySelector('[data-cart-order-text]');
        var copyOrderButton = document.querySelector('[data-cart-copy-order]');
        var clearControls = document.querySelector('[data-cart-clear-controls]');
        var clearRequest = document.querySelector('[data-cart-clear-request]');
        var clearConfirmation = document.querySelector('[data-cart-clear-confirmation]');
        var clearCancel = document.querySelector('[data-cart-clear-cancel]');
        var clearConfirm = document.querySelector('[data-cart-clear-confirm]');
        var liveRegion = document.querySelector('[data-cart-live]');
        var toastRegion = document.querySelector('[data-cart-toast-region]');

        if (!layer || !dialog || !backdrop || !closeButton || !headerTrigger ||
            !itemsList || !itemTemplate || !emptyState || !footer ||
            !orderActions || !whatsappLink) {
            return {
                open: function () {},
                close: function () {},
                render: function () {}
            };
        }

        var isOpen = false;
        var restoreFocusTarget = null;
        var closeTimer = null;
        var backgroundStates = [];
        var bodyHadOverflowHidden = false;

        function announce(message) {
            if (!liveRegion) return;
            liveRegion.textContent = '';
            requestFrame(function () {
                liveRegion.textContent = message;
            });
        }

        function hideOrderFallback() {
            if (orderFallback) orderFallback.hidden = true;
            if (orderText) orderText.value = '';
        }

        function showOrderFallback(message, focusText) {
            whatsappLink.hidden = true;
            whatsappLink.removeAttribute('href');
            whatsappLink.setAttribute('aria-disabled', 'true');
            if (orderFallback) {
                orderFallback.hidden = false;
                if (orderText) {
                    orderText.value = message;
                    if (focusText) {
                        orderText.focus();
                        orderText.select();
                    }
                }
            }
        }

        function getOrderHandoff(cart) {
            var message = buildOrderMessage(cart);
            var url = '';

            try {
                url = buildWhatsAppUrl(message);
            } catch (error) {
                return { message: message, url: '', practical: false };
            }

            return {
                message: message,
                url: url,
                practical: isWhatsAppUrlPractical(url)
            };
        }

        function updateWhatsAppActions(cart) {
            var normalizedCart = normalizeCart(cart);
            var isEmpty = normalizedCart.items.length === 0;

            orderActions.hidden = isEmpty;
            if (isEmpty) {
                whatsappLink.hidden = true;
                whatsappLink.removeAttribute('href');
                whatsappLink.setAttribute('aria-disabled', 'true');
                hideOrderFallback();
                return;
            }

            var handoff = getOrderHandoff(normalizedCart);
            if (!handoff.practical) {
                showOrderFallback(handoff.message, false);
                return;
            }

            whatsappLink.href = handoff.url;
            whatsappLink.hidden = false;
            whatsappLink.setAttribute('aria-disabled', 'false');
            hideOrderFallback();
        }

        function handleWhatsAppClick(event) {
            var cart = readCart();
            if (!cart.items.length) {
                event.preventDefault();
                updateWhatsAppActions(cart);
                return;
            }

            var handoff = getOrderHandoff(cart);
            if (!handoff.practical) {
                event.preventDefault();
                showOrderFallback(handoff.message, true);
                announce('تعذر تجهيز رابط واتساب الكامل. استخدم نسخ نص الطلب.');
                return;
            }

            whatsappLink.href = handoff.url;
        }

        function handleCopyPhone() {
            copyText(getPhoneCopyValue()).then(function (copied) {
                announce(copied
                    ? 'تم نسخ رقم التواصل'
                    : 'تعذر النسخ تلقائيًا. انسخ الرقم الظاهر يدويًا.');
            });
        }

        function handleCopyOrder() {
            var cart = readCart();
            if (!cart.items.length) {
                updateWhatsAppActions(cart);
                return;
            }

            var message = buildOrderMessage(cart);
            orderText.value = message;
            copyText(message).then(function (copied) {
                if (copied) {
                    announce('تم نسخ نص الطلب');
                    return;
                }

                showOrderFallback(message, true);
                announce('تعذر النسخ تلقائيًا. انسخ نص الطلب من الحقل التالي.');
            });
        }

        function resetClearConfirmation(restoreFocus) {
            if (!clearConfirmation || !clearControls) return;

            var wasVisible = !clearConfirmation.hidden;
            clearConfirmation.hidden = true;
            clearControls.hidden = false;

            if (restoreFocus && wasVisible && clearRequest) {
                clearRequest.focus();
            }
        }

        function showClearConfirmation() {
            if (!clearConfirmation || !clearControls || !clearCancel) return;

            clearControls.hidden = true;
            clearConfirmation.hidden = false;
            clearCancel.focus();
        }

        function captureListFocus() {
            var activeElement = document.activeElement;
            if (!activeElement || !itemsList.contains(activeElement)) return null;

            var itemElement = activeElement.closest('[data-cart-item]');
            if (!itemElement) return null;

            return {
                productId: Number(itemElement.getAttribute('data-product-id')),
                action: activeElement.getAttribute('data-cart-action'),
                index: Array.prototype.indexOf.call(itemsList.children, itemElement)
            };
        }

        function restoreListFocus(focusState) {
            if (!focusState) return;

            var matchingItem = itemsList.querySelector('[data-product-id="' + focusState.productId + '"]');
            var matchingControl = matchingItem && focusState.action
                ? matchingItem.querySelector('[data-cart-action="' + focusState.action + '"]')
                : null;

            if (matchingControl && !matchingControl.disabled) {
                matchingControl.focus();
                return;
            }

            if (matchingItem) {
                var availableControl = matchingItem.querySelector('[data-cart-action]:not([disabled])');
                if (availableControl) {
                    availableControl.focus();
                    return;
                }
            }

            if (itemsList.children.length) {
                var fallbackIndex = Math.min(focusState.index, itemsList.children.length - 1);
                var fallbackItem = itemsList.children[fallbackIndex];
                var fallbackControl = fallbackItem.querySelector('[data-cart-action]:not([disabled])');
                if (fallbackControl) {
                    fallbackControl.focus();
                    return;
                }
            }

            if (browseProducts) {
                browseProducts.focus();
            } else {
                closeButton.focus();
            }
        }

        function configureItem(item) {
            var itemElement = itemTemplate.content.firstElementChild.cloneNode(true);
            var image = itemElement.querySelector('[data-cart-item-image]');
            var fallback = itemElement.querySelector('[data-cart-item-fallback]');
            var name = itemElement.querySelector('[data-cart-item-name]');
            var unitPriceEl = itemElement.querySelector('[data-cart-item-unit-price]');
            var itemTotalEl = itemElement.querySelector('[data-cart-item-total]');
            var quantity = itemElement.querySelector('[data-cart-item-quantity]');
            var quantityControls = itemElement.querySelector('[data-cart-quantity-controls]');
            var decrement = itemElement.querySelector('[data-cart-action="decrement"]');
            var increment = itemElement.querySelector('[data-cart-action="increment"]');
            var remove = itemElement.querySelector('[data-cart-action="remove"]');

            itemElement.setAttribute('data-product-id', String(item.productId));
            name.textContent = item.name;
            quantity.textContent = String(item.quantity);

            var price = item.price || 0;
            var itemTotal = price * item.quantity;
            if (unitPriceEl) {
                unitPriceEl.textContent = price > 0 ? (price.toLocaleString('en-US') + ' ر.س') : 'حسب الاختيار';
            }
            if (itemTotalEl) {
                itemTotalEl.textContent = itemTotal > 0 ? (itemTotal.toLocaleString('en-US') + ' ر.س') : '—';
            }

            decrement.disabled = item.quantity <= 1;
            increment.disabled = item.quantity >= MAX_QUANTITY;

            // Image Handling
            if (image) {
                if (item.hasImage && item.imageUrl) {
                    image.src = item.imageUrl;
                    image.classList.remove('hidden');
                    if (fallback) fallback.classList.add('hidden');
                    image.onerror = function () {
                        image.classList.add('hidden');
                        if (fallback) fallback.classList.remove('hidden');
                    };
                } else {
                    image.classList.add('hidden');
                    if (fallback) fallback.classList.remove('hidden');
                }
            }

            return itemElement;
        }

        function render(cart) {
            var normalizedCart = normalizeCart(cart);
            var focusState = captureListFocus();
            var fragment = document.createDocumentFragment();
            var totalPrice = 0;
            var totalQty = 0;

            normalizedCart.items.forEach(function (item) {
                fragment.appendChild(configureItem(item));
                totalPrice += (item.price || 0) * item.quantity;
                totalQty += item.quantity;
            });

            itemsList.replaceChildren(fragment);

            var isEmpty = normalizedCart.items.length === 0;

            // Solved Empty State Conflict with Tailwind .flex:
            if (isEmpty) {
                emptyState.classList.remove('hidden');
                emptyState.classList.add('flex');
                itemsList.classList.add('hidden');
                footer.hidden = true;
            } else {
                emptyState.classList.add('hidden');
                emptyState.classList.remove('flex');
                itemsList.classList.remove('hidden');
                footer.hidden = false;
            }

            // Update Total Price and Header Count Badge
            var totalEl = document.querySelector('[data-cart-total-price]');
            if (totalEl) totalEl.textContent = totalPrice.toLocaleString('en-US') + ' ر.س';

            var headerCountEl = document.querySelector('[data-cart-header-count]');
            if (headerCountEl) headerCountEl.textContent = String(totalQty);

            updateWhatsAppActions(normalizedCart);

            if (isEmpty) {
                resetClearConfirmation(false);
            }

            restoreListFocus(focusState);
        }

        function setBackgroundInert(value) {
            var backgroundElements = [
                document.querySelector('body > header'),
                document.getElementById('main-content'),
                toastRegion
            ].filter(function (element) {
                return Boolean(element);
            });

            if (value) {
                backgroundStates = backgroundElements.map(function (element) {
                    return { element: element, inert: Boolean(element.inert) };
                });
                backgroundStates.forEach(function (state) {
                    state.element.inert = true;
                });
                return;
            }

            backgroundStates.forEach(function (state) {
                state.element.inert = state.inert;
            });
            backgroundStates = [];
        }

        function lockBodyScroll() {
            bodyHadOverflowHidden = document.body.classList.contains('overflow-hidden');
            document.body.classList.add('overflow-hidden');
        }

        function unlockBodyScroll() {
            if (!bodyHadOverflowHidden) {
                document.body.classList.remove('overflow-hidden');
            }
        }

        function canRestoreFocus(element) {
            return Boolean(element && element.isConnected && !element.disabled &&
                !element.closest('[hidden]') && typeof element.focus === 'function');
        }

        function finishClose(shouldRestoreFocus) {
            layer.hidden = true;
            setBackgroundInert(false);
            unlockBodyScroll();
            resetClearConfirmation(false);

            var target = canRestoreFocus(restoreFocusTarget)
                ? restoreFocusTarget
                : headerTrigger;
            restoreFocusTarget = null;

            if (shouldRestoreFocus && canRestoreFocus(target)) {
                target.focus();
            }
        }

        function close(options) {
            if (!isOpen) return;

            var settings = options || {};
            isOpen = false;
            dialog.setAttribute('data-open', 'false');
            backdrop.setAttribute('data-open', 'false');
            var cartTriggers = document.querySelectorAll('[data-cart-trigger]');
            cartTriggers.forEach(function (trigger) {
                trigger.setAttribute('aria-expanded', 'false');
            });

            if (closeTimer !== null) {
                window.clearTimeout(closeTimer);
                closeTimer = null;
            }

            var closeDelay = settings.immediate || reducedMotion.matches
                ? 0
                : CART_TRANSITION_DURATION_MS;

            if (closeDelay === 0) {
                finishClose(settings.restoreFocus !== false);
                return;
            }

            closeTimer = window.setTimeout(function () {
                closeTimer = null;
                finishClose(settings.restoreFocus !== false);
            }, closeDelay);
        }

        function open(opener, openedFromToast) {
            if (isOpen) {
                closeButton.focus();
                return;
            }

            if (closeTimer !== null) {
                window.clearTimeout(closeTimer);
                closeTimer = null;
                finishClose(false);
            }

            if (openedFromToast && toastController) {
                toastController.hide();
            }

            restoreFocusTarget = openedFromToast ? headerTrigger : opener;
            if (!canRestoreFocus(restoreFocusTarget)) {
                restoreFocusTarget = headerTrigger;
            }

            var activeCart = healCartPricesFromPage(readCart());
            render(activeCart);
            refreshProductNames();
            resetClearConfirmation(false);
            layer.hidden = false;
            setBackgroundInert(true);
            lockBodyScroll();
            var cartTriggers = document.querySelectorAll('[data-cart-trigger]');
            cartTriggers.forEach(function (trigger) {
                trigger.setAttribute('aria-expanded', 'true');
            });
            isOpen = true;
            closeButton.focus();

            requestFrame(function () {
                backdrop.setAttribute('data-open', 'true');
                dialog.setAttribute('data-open', 'true');
            });
        }

        function getFocusableElements() {
            var selector = 'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), ' +
                'textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

            return Array.prototype.slice.call(dialog.querySelectorAll(selector)).filter(function (element) {
                return !element.closest('[hidden]');
            });
        }

        function trapFocus(event) {
            if (!isOpen || event.key !== 'Tab') return;

            var focusableElements = getFocusableElements();
            if (!focusableElements.length) {
                event.preventDefault();
                dialog.focus();
                return;
            }

            var first = focusableElements[0];
            var last = focusableElements[focusableElements.length - 1];

            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                first.focus();
            } else if (!dialog.contains(document.activeElement)) {
                event.preventDefault();
                first.focus();
            }
        }

        function handleCartAction(button) {
            var itemElement = button.closest('[data-cart-item]');
            if (!itemElement) return;

            var productId = Number(itemElement.getAttribute('data-product-id'));
            var action = button.getAttribute('data-cart-action');
            var cart = readCart();
            var item = cart.items.find(function (cartItem) {
                return cartItem.productId === productId;
            });

            if (!item) return;

            if (action === 'increment') {
                var incrementResult = setQuantity(productId, item.quantity + 1);
                if (incrementResult.changed) {
                    announce('أصبحت كمية ' + item.name + ': ' + (item.quantity + 1));
                }
                return;
            }

            if (action === 'decrement') {
                var decrementResult = setQuantity(productId, item.quantity - 1);
                if (decrementResult.changed) {
                    announce('أصبحت كمية ' + item.name + ': ' + (item.quantity - 1));
                }
                return;
            }

            if (action === 'remove') {
                var removeResult = removeProduct(productId);
                if (removeResult.changed) {
                    announce('تمت إزالة ' + item.name + ' من قائمة الطلبات');
                }
            }
        }

        var cartTriggers = document.querySelectorAll('[data-cart-trigger]');
        cartTriggers.forEach(function (btn) {
            btn.addEventListener('click', function () {
                open(btn, false);
            });
        });

        closeButton.addEventListener('click', function () {
            close();
        });

        backdrop.addEventListener('click', function () {
            close();
        });

        if (browseProducts) {
            browseProducts.addEventListener('click', function () {
                close({ immediate: true, restoreFocus: false });
            });
        }

        whatsappLink.addEventListener('click', handleWhatsAppClick);
        if (copyPhoneButton) copyPhoneButton.addEventListener('click', handleCopyPhone);
        if (copyOrderButton) copyOrderButton.addEventListener('click', handleCopyOrder);

        itemsList.addEventListener('click', function (event) {
            if (!(event.target instanceof window.Element)) return;
            var actionButton = event.target.closest('[data-cart-action]');
            if (!actionButton || actionButton.disabled) return;
            handleCartAction(actionButton);
        });

        if (clearRequest) {
            clearRequest.addEventListener('click', showClearConfirmation);
        }

        if (clearCancel) {
            clearCancel.addEventListener('click', function () {
                resetClearConfirmation(true);
            });
        }

        if (clearConfirm) {
            clearConfirm.addEventListener('click', function () {
                var result = clearCart();
                if (!result.changed) return;

                announce('تم إفراغ قائمة الطلبات');
                requestFrame(function () {
                    browseProducts.focus();
                });
            });
        }

        document.addEventListener('keydown', function (event) {
            if (!isOpen) return;

            if (event.key === 'Escape') {
                event.preventDefault();
                if (clearConfirmation && !clearConfirmation.hidden) {
                    resetClearConfirmation(true);
                } else {
                    close();
                }
                return;
            }

            trapFocus(event);
        });

        document.addEventListener(CART_OPEN_REQUESTED_EVENT, function (event) {
            var openedFromToast = Boolean(event.detail && event.detail.source === 'toast');
            open(openedFromToast ? headerTrigger : document.activeElement, openedFromToast);
        });

        document.addEventListener(CART_CHANGED_EVENT, function (event) {
            if (!isOpen || !event.detail || !event.detail.cart) return;

            render(event.detail.cart);
            if (event.detail.source === 'storage') {
                announce('تم تحديث قائمة الطلبات');
            }
        });

        return {
            open: open,
            close: close,
            render: render
        };
    }

    function dispatchCartChanged(cart, source) {
        document.dispatchEvent(new window.CustomEvent(CART_CHANGED_EVENT, {
            detail: {
                cart: cloneCart(cart),
                totalQuantity: getTotalQuantity(cart),
                source: source
            }
        }));
    }

    function addProduct(product) {
        if (!product || !Number.isInteger(product.productId) || product.productId <= 0) {
            return { changed: false, reason: 'invalid-product', cart: readCart() };
        }

        var name = normalizeName(product.name);
        if (!name) {
            return { changed: false, reason: 'invalid-product', cart: readCart() };
        }

        var cart = readCart();
        var existingItem = cart.items.find(function (item) {
            return item.productId === product.productId;
        });

        var qtyToAdd = (typeof product.quantity === 'number' && Number.isInteger(product.quantity) && product.quantity > 0) ? product.quantity : 1;

        if (existingItem) {
            if (existingItem.quantity >= MAX_QUANTITY) {
                return { changed: false, reason: 'maximum-quantity', cart: cart };
            }

            existingItem.quantity = Math.min(MAX_QUANTITY, existingItem.quantity + qtyToAdd);
            existingItem.name = name;
            if (typeof product.price === 'number' && (product.price > 0 || !existingItem.price)) {
                existingItem.price = product.price;
            }
            if (typeof product.hasImage === 'boolean') {
                existingItem.hasImage = product.hasImage;
            }
        } else {
            var item = {
                productId: product.productId,
                name: name,
                quantity: Math.min(MAX_QUANTITY, qtyToAdd),
                price: typeof product.price === 'number' ? product.price : 0,
                hasImage: Boolean(product.hasImage)
            };
            var imageUrl = normalizeImageUrl(product.imageUrl);

            if (imageUrl) {
                item.imageUrl = imageUrl;
            }

            cart.items.push(item);
        }

        var savedCart = saveCart(cart);
        updateCounter(savedCart);
        animateCounter();
        dispatchCartChanged(savedCart, 'add');

        return { changed: true, cart: cloneCart(savedCart) };
    }

    function setQuantity(productId, quantity) {
        if (!Number.isInteger(productId) || productId <= 0) {
            return { changed: false, reason: 'invalid-product', cart: readCart() };
        }

        if (!Number.isInteger(quantity) || quantity < 1 || quantity > MAX_QUANTITY) {
            return { changed: false, reason: 'invalid-quantity', cart: readCart() };
        }

        var cart = readCart();
        var item = cart.items.find(function (cartItem) {
            return cartItem.productId === productId;
        });

        if (!item) {
            return { changed: false, reason: 'product-not-found', cart: cart };
        }

        if (item.quantity === quantity) {
            return { changed: false, reason: 'quantity-unchanged', cart: cart };
        }

        var previousQuantity = item.quantity;
        item.quantity = quantity;

        var savedCart = saveCart(cart);
        updateCounter(savedCart);
        if (quantity > previousQuantity) animateCounter();
        dispatchCartChanged(savedCart, 'quantity');

        return { changed: true, cart: cloneCart(savedCart) };
    }

    function removeProduct(productId) {
        if (!Number.isInteger(productId) || productId <= 0) {
            return { changed: false, reason: 'invalid-product', cart: readCart() };
        }

        var cart = readCart();
        var itemIndex = cart.items.findIndex(function (item) {
            return item.productId === productId;
        });

        if (itemIndex < 0) {
            return { changed: false, reason: 'product-not-found', cart: cart };
        }

        var removedItem = cart.items.splice(itemIndex, 1)[0];
        var savedCart = saveCart(cart);
        updateCounter(savedCart);
        dispatchCartChanged(savedCart, 'remove');

        return {
            changed: true,
            cart: cloneCart(savedCart),
            removedItem: cloneCart({ version: CART_VERSION, items: [removedItem] }).items[0]
        };
    }

    function clearCart() {
        var cart = readCart();
        if (!cart.items.length) {
            return { changed: false, reason: 'cart-empty', cart: cart };
        }

        var savedCart = saveCart(createEmptyCart());
        updateCounter(savedCart);
        dispatchCartChanged(savedCart, 'clear');

        return { changed: true, cart: cloneCart(savedCart) };
    }

    function healCartPricesFromPage(cart) {
        if (!cart || !Array.isArray(cart.items)) return cart;
        var changed = false;
        cart.items.forEach(function (item) {
            if (!item.price || item.price <= 0) {
                var card = document.querySelector('[data-product-card][data-product-id="' + item.productId + '"], [data-current-product-id="' + item.productId + '"]');
                if (card) {
                    var priceAttr = card.querySelector('[data-product-price]');
                    var raw = priceAttr ? parseFloat(priceAttr.getAttribute('data-product-price')) : NaN;
                    if (isNaN(raw) || raw <= 0) {
                        var dataEl = card.querySelector('data[value]');
                        if (dataEl) raw = parseFloat(dataEl.getAttribute('value'));
                    }
                    if (!isNaN(raw) && raw > 0) {
                        item.price = raw;
                        changed = true;
                    }
                }
            }
        });
        if (changed) {
            saveCart(cart);
        }
        return cart;
    }

    function readProductFromButton(button) {
        var productId = Number(button.getAttribute('data-product-id'));
        if (!Number.isInteger(productId) || productId <= 0) return null;
        var rawPrice = parseFloat(button.getAttribute('data-product-price'));

        // Defensive Fallback: If price is missing or 0 on the button, search card elements
        if (isNaN(rawPrice) || rawPrice <= 0) {
            var card = button.closest('[data-product-card], article, figure');
            if (card) {
                var wishlistBtn = card.querySelector('[data-wishlist-btn][data-product-price]');
                if (wishlistBtn) {
                    var wp = parseFloat(wishlistBtn.getAttribute('data-product-price'));
                    if (!isNaN(wp) && wp > 0) rawPrice = wp;
                }
                if (isNaN(rawPrice) || rawPrice <= 0) {
                    var dataEl = card.querySelector('data[value]');
                    if (dataEl) {
                        var dp = parseFloat(dataEl.getAttribute('value'));
                        if (!isNaN(dp) && dp > 0) rawPrice = dp;
                    }
                }
            }
        }

        var rawQty = parseInt(button.getAttribute('data-product-quantity'), 10);
        var quantity = (!isNaN(rawQty) && rawQty > 0) ? rawQty : 1;

        return {
            productId: productId,
            name: button.getAttribute('data-product-name') || '',
            imageUrl: button.getAttribute('data-product-image-url') || '',
            hasImage: button.getAttribute('data-product-has-image') === 'true',
            price: (!isNaN(rawPrice) && rawPrice >= 0) ? rawPrice : 0,
            quantity: quantity
        };
    }

    function handleAddToOrder(event) {
        if (!(event.target instanceof window.Element)) return;

        var button = event.target.closest('[data-add-to-order]');
        if (!button) return;
        if (button.getAttribute('data-cart-feedback-active') === 'true') return;
        if (button.disabled || button.getAttribute('aria-disabled') === 'true') return;
        if (button.getAttribute('data-product-available') !== 'true') return;

        var product = readProductFromButton(button);
        if (!product) return;

        var result = addProduct(product);
        if (!result.changed) return;

        var feedbackProduct = {
            name: normalizeName(product.name),
            imageUrl: normalizeImageUrl(product.imageUrl)
        };

        showButtonSuccess(button, feedbackProduct.name);
        toastController.show(feedbackProduct);
    }

    function handleStorageChange(event) {
        if (event.key !== STORAGE_KEY) return;

        currentCart = parseStoredCart(event.newValue);
        updateCounter(currentCart);
        dispatchCartChanged(currentCart, 'storage');
        refreshProductNames();
    }

    function refresh() {
        var cart = readCart();
        updateCounter(cart);
        refreshProductNames();
        return cloneCart(cart);
    }

    currentCart = readCart();
    currentCart = healCartPricesFromPage(currentCart);
    updateCounter(currentCart);
    toastController = createToastController();
    cartDialogController = createCartDialogController();
    refreshProductNames();

    document.addEventListener('click', handleAddToOrder);
    window.addEventListener('storage', handleStorageChange);

    window.AlAmwajCart = Object.freeze({
        key: STORAGE_KEY,
        getCart: function () {
            return readCart();
        },
        getTotalQuantity: function () {
            return getTotalQuantity(readCart());
        },
        addProduct: addProduct,
        setQuantity: setQuantity,
        removeProduct: removeProduct,
        clearCart: clearCart,
        refresh: refresh
    });
})(window, document);
