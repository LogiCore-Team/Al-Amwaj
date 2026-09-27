/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Page Transition Controller
 * Slim top progress bar for instant visual feedback on navigation
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var topBar = document.getElementById('amwaj-top-bar');
    var topBarFill = document.getElementById('amwaj-top-bar-fill');
    var progressTimer = null;

    function startTopBar() {
        if (!topBar || !topBarFill) return;
        if (progressTimer) clearInterval(progressTimer);

        topBar.style.opacity = '1';
        topBarFill.style.width = '25%';

        var current = 25;
        progressTimer = setInterval(function () {
            if (current < 85) {
                current += Math.random() * 15;
                topBarFill.style.width = Math.min(85, current) + '%';
            }
        }, 150);
    }

    function finishTopBar() {
        if (!topBar || !topBarFill) return;
        if (progressTimer) clearInterval(progressTimer);

        topBarFill.style.width = '100%';
        window.setTimeout(function () {
            topBar.style.opacity = '0';
            window.setTimeout(function () {
                topBarFill.style.width = '0%';
            }, 250);
        }, 150);
    }

    function initPageTransitions() {
        document.addEventListener('click', function (e) {
            var link = e.target.closest('a');
            if (!link) return;

            var href = link.getAttribute('href');
            if (!href) return;

            if (
                href.startsWith('#') ||
                href.startsWith('javascript:') ||
                href.startsWith('tel:') ||
                href.startsWith('mailto:') ||
                href.startsWith('https://wa.me') ||
                link.target === '_blank' ||
                link.hasAttribute('download') ||
                link.closest('[data-cart-trigger]') ||
                link.closest('[data-wishlist-trigger]') ||
                link.closest('[data-filter-trigger]') ||
                e.ctrlKey || e.metaKey || e.shiftKey
            ) {
                return;
            }

            startTopBar();
        });

        window.addEventListener('pageshow', finishTopBar);
        window.addEventListener('load', finishTopBar);
    }

    initPageTransitions();
})(window, document);

