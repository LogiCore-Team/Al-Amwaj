/**
 * =========================================================================
 * Al-Amwaj Marine Storefront — Product Card Component Engine
 * High-performance, mobile-optimized component handling:
 *  1. Wishlist Button sync & toggling via Event Delegation
 *  2. Hover Image Cycling (Strictly enabled for desktop pointer devices only,
 *     with zero background image preloading bandwidth waste on mobile)
 * =========================================================================
 */
(function (window, document) {
  'use strict';

  var canHover = typeof window.matchMedia === 'function' &&
    window.matchMedia('(hover: hover) and (pointer: fine)').matches;

  // Visual state controller for heart button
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
      window.setTimeout(function () {
        icon.style.transform = 'scale(1)';
      }, 180);
    }
  }

  // Fast single-pass read of all favorite IDs into a Set
  function getFavoriteIdsSet() {
    if (window.AlAmwajWishlist && typeof window.AlAmwajWishlist.getItems === 'function') {
      try {
        var items = window.AlAmwajWishlist.getItems();
        return new Set(items.map(function (it) { return Number(it.id); }));
      } catch (_) {}
    }

    try {
      var raw = localStorage.getItem('alamwaj:wishlist:v1');
      if (raw) {
        var parsed = JSON.parse(raw);
        if (Array.isArray(parsed)) {
          return new Set(parsed.map(function (it) { return Number(it.id); }));
        }
      }
    } catch (_) {}

    return new Set();
  }

  function getButtonProductId(btn) {
    var id = parseInt(btn.getAttribute('data-product-id'), 10);
    if (id) return id;
    var card = btn.closest('[data-product-card]');
    if (card) {
      return parseInt(card.getAttribute('data-product-id'), 10) || 0;
    }
    return 0;
  }

  // Instant O(1) sync of all wishlist buttons currently in DOM
  function syncAllWishlistButtons() {
    var buttons = document.querySelectorAll('[data-wishlist-btn]');
    if (!buttons.length) return;

    var favSet = getFavoriteIdsSet();
    buttons.forEach(function (btn) {
      var id = getButtonProductId(btn);
      if (!id) return;
      var isFav = favSet.has(id);
      setButtonState(btn, isFav, false);
    });
  }

  // Wishlist click handler via Event Delegation
  function handleWishlistClick(e) {
    var btn = e.target.closest('[data-wishlist-btn]');
    if (!btn) return;

    e.preventDefault();
    e.stopPropagation();

    var id = getButtonProductId(btn);
    if (!id) return;

    var card = btn.closest('[data-product-card]');
    var name = btn.getAttribute('data-product-name') ||
      (card && card.getAttribute('data-product-name')) || '';
    var price = parseFloat(btn.getAttribute('data-product-price') ||
      (card && card.getAttribute('data-product-price'))) || 0;
    var imageUrl = btn.getAttribute('data-product-image-url') ||
      (card && card.getAttribute('data-product-image-url')) || '';
    var hasImage = (btn.getAttribute('data-product-has-image') ||
      (card && card.getAttribute('data-product-has-image'))) === 'true';

    // Fallback if missing
    if (!name && card) {
      var addBtn = card.querySelector('[data-add-to-order], [data-add-to-cart]');
      if (addBtn) {
        name = addBtn.getAttribute('data-product-name') || '';
        price = parseFloat(addBtn.getAttribute('data-product-price')) || price;
        imageUrl = addBtn.getAttribute('data-product-image-url') || imageUrl;
        hasImage = addBtn.getAttribute('data-product-has-image') === 'true';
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
      document.querySelectorAll('[data-wishlist-btn]').forEach(function (b) {
        if (getButtonProductId(b) === id) {
          setButtonState(b, isNowFav, true);
        }
      });
    }
  }

  // =========================================================================
  // Desktop-Only Image Hover Cycling (Just-In-Time, Zero Mobile Preload)
  // =========================================================================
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
    img.style.opacity = '0.35';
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
    // Strictly disable on touch / mobile devices to eliminate bandwidth waste
    if (!canHover) return;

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

      card.addEventListener('mouseenter', function () {
        swapImage(img, urls[1]);
        if (urls.length > 2) {
          timerId = window.setTimeout(function () {
            swapImage(img, urls[2]);
          }, 4500);
        }
      });

      card.addEventListener('mouseleave', function () {
        if (timerId) {
          window.clearTimeout(timerId);
          timerId = null;
        }
        swapImage(img, originalSrc);
      });
    });
  }

  function initAll() {
    syncAllWishlistButtons();
    initImageCycling();
  }

  // Wire event delegation on document for all wishlist buttons
  document.addEventListener('click', handleWishlistClick);

  // Sync state on external events & browser navigation
  window.addEventListener('al-amwaj:wishlist-changed', syncAllWishlistButtons);
  window.addEventListener('storage', syncAllWishlistButtons);
  window.addEventListener('pageshow', syncAllWishlistButtons);

  // Expose global init helper
  window.initProductCards = initAll;

  // Immediate sync on load
  syncAllWishlistButtons();

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initAll);
  } else {
    initAll();
  }
})(window, document);
