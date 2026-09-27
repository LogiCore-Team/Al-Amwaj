/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Page Loader & Transition Controller
 * Features:
 *   1. Initial Splash Screen (Session-aware, smooth fade-out, zero lag)
 *   2. Top Slim Progress Bar for Instant Feedback on Page Clicks
 * =========================================================================
 */
(function (window, document) {
    'use strict';

    var SPLASH_SESSION_KEY = 'alamwaj_splash_shown_v1';
    var splash = document.getElementById('amwaj-splash-screen');
    var topBar = document.getElementById('amwaj-top-bar');
    var topBarFill = document.getElementById('amwaj-top-bar-fill');
    var progressTimer = null;

    /* -------------------------------------------------------------
     * 1. شاشة البداية (تظهر عند الدخول الأول في الجلسة وتختفي فوراً)
     * ------------------------------------------------------------- */
    function dismissSplash() {
        if (!splash) return;
        splash.classList.add('amwaj-splash-hidden');
        splash.style.opacity = '0';
        splash.style.pointerEvents = 'none';
        window.setTimeout(function () {
            if (splash.parentNode) {
                splash.style.display = 'none';
            }
        }, 550);
    }

    function initSplash() {
        if (!splash) return;

        var alreadyShown = false;
        try {
            alreadyShown = sessionStorage.getItem(SPLASH_SESSION_KEY) === 'true';
        } catch (_) {}

        // إذا شاهد المستخدم الشاشة الترحيبية مسبقاً في هذه الجلسة، تُخفى فوراً دون تعطيله
        if (alreadyShown) {
            splash.style.display = 'none';
            return;
        }

        try {
            sessionStorage.setItem(SPLASH_SESSION_KEY, 'true');
        } catch (_) {}

        // إخفاء الشاشة فور اكتمال تنزيل مكونات الصفحة
        var minDelayPassed = false;
        var windowLoaded = document.readyState === 'complete';

        // مهلة دنيا 500ms لظهور سلس ووقور للشعار
        window.setTimeout(function () {
            minDelayPassed = true;
            if (windowLoaded) {
                dismissSplash();
            }
        }, 500);

        if (!windowLoaded) {
            window.addEventListener('load', function () {
                windowLoaded = true;
                if (minDelayPassed) {
                    dismissSplash();
                }
            });
        }

        // صمام أمان أقصى (1.2 ثانية) حتى لا يُعلق المستخدم أبداً في حال بطء أي صورة
        window.setTimeout(function () {
            dismissSplash();
        }, 1200);
    }

    /* -------------------------------------------------------------
     * 2. شريط التقدم العلوي عند الانتقال بين صفحات المتجر
     * ------------------------------------------------------------- */
    function startTopBar() {
        if (!topBar || !topBarFill) return;
        if (progressTimer) clearInterval(progressTimer);

        topBar.style.opacity = '1';
        topBarFill.style.width = '20%';

        var current = 20;
        progressTimer = setInterval(function () {
            if (current < 85) {
                current += Math.random() * 15;
                topBarFill.style.width = Math.min(85, current) + '%';
            }
        }, 160);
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
        }, 180);
    }

    function initPageTransitions() {
        // استشعار النقر على الروابط الداخلية للمتجر
        document.addEventListener('click', function (e) {
            var link = e.target.closest('a');
            if (!link) return;

            var href = link.getAttribute('href');
            if (!href) return;

            // تجاهل الروابط الخاصة أو الخارجية أو النوافذ الجانبية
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
                e.ctrlKey || e.metaKey || e.shiftKey
            ) {
                return;
            }

            // تفعيل مؤشر التحميل العلوي فوراً
            startTopBar();
        });

        // عند الرجوع أو التقدم بسجل المتصفح
        window.addEventListener('pageshow', function () {
            finishTopBar();
        });

        window.addEventListener('beforeunload', function () {
            if (topBar && topBarFill) {
                topBar.style.opacity = '1';
                topBarFill.style.width = '95%';
            }
        });
    }

    // تشغيل فوري
    initSplash();
    initPageTransitions();

})(window, document);
