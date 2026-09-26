/**
 * Header Mobile Navigation Drawer Controller
 * Al-Amwaj Fishing Storefront
 *
 * Provides accessible, smooth off-canvas navigation for mobile viewports.
 * Strict Vanilla JS - Zero external dependencies.
 */
(function () {
  'use strict';

  function initHeaderDrawer() {
    var openBtn = document.querySelector('[data-mobile-drawer-open]');
    var closeBtn = document.querySelector('[data-mobile-drawer-close]');
    var backdrop = document.querySelector('[data-mobile-drawer-backdrop]');
    var panel = document.querySelector('[data-mobile-drawer-panel]');

    if (!openBtn || !panel) {
      return;
    }

    var isOpen = false;

    function openDrawer() {
      if (isOpen) return;
      isOpen = true;
      openBtn.setAttribute('aria-expanded', 'true');
      panel.classList.remove('invisible', 'opacity-0', 'pointer-events-none');
      panel.classList.add('is-open');

      if (backdrop) {
        backdrop.classList.remove('invisible', 'opacity-0', 'pointer-events-none');
        backdrop.classList.add('is-open');
      }

      document.body.classList.add('mobile-drawer-open');

      if (closeBtn) {
        closeBtn.focus();
      }
    }

    function closeDrawer() {
      if (!isOpen) return;
      isOpen = false;
      openBtn.setAttribute('aria-expanded', 'false');
      panel.classList.remove('is-open');

      if (backdrop) {
        backdrop.classList.remove('is-open');
      }

      document.body.classList.remove('mobile-drawer-open');

      setTimeout(function () {
        if (!isOpen) {
          panel.classList.add('invisible', 'pointer-events-none');
          if (backdrop) {
            backdrop.classList.add('invisible', 'pointer-events-none');
          }
        }
      }, 300);

      openBtn.focus();
    }

    openBtn.addEventListener('click', function (e) {
      e.preventDefault();
      openDrawer();
    });

    if (closeBtn) {
      closeBtn.addEventListener('click', function (e) {
        e.preventDefault();
        closeDrawer();
      });
    }

    if (backdrop) {
      backdrop.addEventListener('click', function (e) {
        e.preventDefault();
        closeDrawer();
      });
    }

    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && isOpen) {
        closeDrawer();
      }
    });

    // Close when clicking any link inside the drawer
    panel.querySelectorAll('a').forEach(function (link) {
      link.addEventListener('click', function () {
        closeDrawer();
      });
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initHeaderDrawer);
  } else {
    initHeaderDrawer();
  }
})();
