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

