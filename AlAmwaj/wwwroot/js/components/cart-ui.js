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
