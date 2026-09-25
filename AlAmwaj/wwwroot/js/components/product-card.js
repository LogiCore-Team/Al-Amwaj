/**
 * Product Card — Wishlist & Hover Image Cycling
 *
 * 1. Wishlist Button:
 *    - Toggles active (filled red heart) / inactive (outline heart).
 *    - Persists state in localStorage across sessions.
 *    - Animates smoothly on click with bounce effect.
 *    - Prevents navigation to product details when clicked.
 *
 * 2. Hover Image Cycling:
 *    - Hover immediately reveals image #2.
 *    - After 5 seconds of continuous hover, reveals image #3 (if available).
 *    - On mouseleave, restores primary image #1 immediately.
 *    - Preloads images in the background.
 */
(function () {
  'use strict';

  var WISHLIST_KEY = 'alamwaj_wishlist_ids';

  function getWishlist() {
    try {
      var raw = localStorage.getItem(WISHLIST_KEY);
      return raw ? JSON.parse(raw) : [];
    } catch (_) {
      return [];
    }
  }

  function saveWishlist(list) {
    try {
      localStorage.setItem(WISHLIST_KEY, JSON.stringify(list));
    } catch (_) {}
  }

  function setButtonState(btn, isFav, animate) {
    var icon = btn.querySelector('[data-wishlist-icon]');
    if (isFav) {
      btn.classList.add('text-red-500', 'border-red-200', 'bg-red-50/90');
      btn.classList.remove('text-[#9CA3AF]', 'border-[#E3E9EF]', 'bg-white');
      if (icon) {
        icon.setAttribute('fill', 'currentColor');
        icon.classList.add('text-red-500');
      }
      btn.setAttribute('aria-label', 'إزالة من المفضلة');
      btn.setAttribute('title', 'إزالة من المفضلة');
    } else {
      btn.classList.remove('text-red-500', 'border-red-200', 'bg-red-50/90');
      btn.classList.add('text-[#9CA3AF]', 'border-[#E3E9EF]', 'bg-white');
      if (icon) {
        icon.setAttribute('fill', 'none');
        icon.classList.remove('text-red-500');
      }
      btn.setAttribute('aria-label', 'إضافة للمفضلة');
      btn.setAttribute('title', 'إضافة للمفضلة');
    }

    if (animate && icon) {
      icon.style.transform = 'scale(1.35)';
      setTimeout(function () {
        icon.style.transform = 'scale(1)';
      }, 180);
    }
  }

  function initWishlist() {
    var wishlist = getWishlist();
    var buttons = document.querySelectorAll('[data-wishlist-btn]');

    buttons.forEach(function (btn) {
      var id = btn.getAttribute('data-product-id');
      if (!id) return;

      var isFav = wishlist.indexOf(id) !== -1;
      setButtonState(btn, isFav, false);

      // Avoid attaching duplicate listeners if re-initialized
      if (btn.dataset.wishlistAttached) return;
      btn.dataset.wishlistAttached = 'true';

      btn.addEventListener('click', function (e) {
        e.preventDefault();
        e.stopPropagation();

        var current = getWishlist();
        var index = current.indexOf(id);
        var newlyFav = false;

        if (index === -1) {
          current.push(id);
          newlyFav = true;
        } else {
          current.splice(index, 1);
          newlyFav = false;
        }

        saveWishlist(current);

        // Update all buttons for this product ID across the page
        var allSame = document.querySelectorAll('[data-wishlist-btn][data-product-id="' + id + '"]');
        allSame.forEach(function (b) {
          setButtonState(b, newlyFav, true);
        });
      });
    });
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

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initAll);
  } else {
    initAll();
  }
})();
