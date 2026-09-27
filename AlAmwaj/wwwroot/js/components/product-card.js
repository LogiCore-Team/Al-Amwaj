/**
 * Product Card — Wishlist & Hover Image Cycling
 *
 * 1. Wishlist Button:
 *    - Toggles active (filled red heart) / inactive (outline heart).
 *    - Persists state in localStorage across sessions.
 *    - Animates smoothly on click with bounce effect.
 *    - Prevents navigation to product details when clicked.
 *    - Instant sync across all pages, page transitions, and storage events.
 *
 * 2. Hover Image Cycling:
 *    - Hover immediately reveals image #2.
 *    - After 5 seconds of continuous hover, reveals image #3 (if available).
 *    - On mouseleave, restores primary image #1 immediately.
 *    - Preloads images in the background.
 */
(function () {
  'use strict';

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
      setTimeout(function () {
        icon.style.transform = 'scale(1)';
      }, 180);
    }
  }

  function isItemInWishlist(id) {
    if (!id) return false;
    var numId = parseInt(id, 10);
    if (isNaN(numId)) return false;

    // Use AlAmwajWishlist API if available
    if (window.AlAmwajWishlist && typeof window.AlAmwajWishlist.hasItem === 'function') {
      return window.AlAmwajWishlist.hasItem(numId);
    }

    // Fallback: read directly from localStorage for initial page load sync
    try {
      var raw = localStorage.getItem('alamwaj:wishlist:v1');
      if (raw) {
        var items = JSON.parse(raw);
        if (Array.isArray(items)) {
          return items.some(function (it) { return parseInt(it.id, 10) === numId; });
        }
      }
      // Also check legacy key
      var legacy = localStorage.getItem('alamwaj_wishlist_ids');
      if (legacy) {
        var ids = JSON.parse(legacy);
        if (Array.isArray(ids)) {
          return ids.some(function (it) { return parseInt(it, 10) === numId; });
        }
      }
    } catch (_) {}
    return false;
  }

  function syncAllWishlistButtons() {
    var buttons = document.querySelectorAll('[data-wishlist-btn]');
    buttons.forEach(function (btn) {
      var id = parseInt(btn.getAttribute('data-product-id'), 10);
      if (!id) return;
      var isFav = isItemInWishlist(id);
      setButtonState(btn, isFav, false);
    });
  }

  function initWishlist() {
    syncAllWishlistButtons();

    var buttons = document.querySelectorAll('[data-wishlist-btn]');
    buttons.forEach(function (btn) {
      if (btn.dataset.wishlistAttached) return;
      btn.dataset.wishlistAttached = 'true';

      btn.addEventListener('click', function (e) {
        e.preventDefault();
        e.stopPropagation();

        var id = parseInt(btn.getAttribute('data-product-id'), 10);
        if (!id) return;

        var name = btn.getAttribute('data-product-name');
        var price = parseFloat(btn.getAttribute('data-product-price')) || 0;
        var imageUrl = btn.getAttribute('data-product-image-url') || '';
        var hasImage = btn.getAttribute('data-product-has-image') === 'true';

        // Fallback to card attributes if missing on button
        if (!name) {
          var card = btn.closest('[data-product-card]');
          if (card) {
            var addBtn = card.querySelector('[data-add-to-order]');
            if (addBtn) {
              name = addBtn.getAttribute('data-product-name') || '';
              price = parseFloat(addBtn.getAttribute('data-product-price')) || 0;
              imageUrl = addBtn.getAttribute('data-product-image-url') || '';
              hasImage = addBtn.getAttribute('data-product-has-image') === 'true';
            }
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
          var allSame = document.querySelectorAll('[data-wishlist-btn][data-product-id="' + id + '"]');
          allSame.forEach(function (b) {
            setButtonState(b, isNowFav, true);
          });
        }
      });
    });

    // Listen to changes from Drawer, other tabs, or browser navigation
    window.addEventListener('al-amwaj:wishlist-changed', syncAllWishlistButtons);
    window.addEventListener('storage', syncAllWishlistButtons);
    window.addEventListener('pageshow', syncAllWishlistButtons);
  }

  /* --- Image Hover Cycling --- */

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
    img.style.opacity = '0.3';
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

      for (var i = 1; i < urls.length; i++) {
        var preload = new Image();
        preload.src = urls[i];
      }

      card.addEventListener('mouseenter', function () {
        swapImage(img, urls[1]);
        if (urls.length > 2) {
          timerId = setTimeout(function () {
            swapImage(img, urls[2]);
          }, 5000);
        }
      });

      card.addEventListener('mouseleave', function () {
        if (timerId) {
          clearTimeout(timerId);
          timerId = null;
        }
        swapImage(img, originalSrc);
      });
    });
  }

  function initAll() {
    initWishlist();
    initImageCycling();
  }

  window.initProductCards = initAll;

  // Immediate sync on load
  syncAllWishlistButtons();

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initAll);
  } else {
    initAll();
  }
})();
