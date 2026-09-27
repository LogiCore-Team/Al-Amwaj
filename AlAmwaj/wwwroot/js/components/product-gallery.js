/**
 * Product Details Gallery Component
 * Handles multiple product images: thumbnail switching, touch swipe on mobile,
 * arrow navigation, image counter badge, and background preloading.
 */
(function () {
  'use strict';

  function initProductGallery() {
    var galleryMain = document.querySelector('[data-gallery-main]');
    if (!galleryMain) return;

    var displayImg = galleryMain.querySelector('[data-gallery-display]');
    var currentBadge = galleryMain.querySelector('[data-gallery-current]');
    var prevBtn = galleryMain.querySelector('[data-gallery-prev]');
    var nextBtn = galleryMain.querySelector('[data-gallery-next]');
    var thumbs = Array.from(document.querySelectorAll('[data-gallery-thumb]'));

    if (!displayImg || thumbs.length <= 1) return;

    var currentIndex = 0;
    var totalImages = thumbs.length;

    // Preload all thumbnail full-size images
    thumbs.forEach(function (thumb) {
      var src = thumb.getAttribute('data-image-src');
      if (src) {
        var img = new Image();
        img.src = src;
      }
    });

    function setActiveImage(index, animate) {
      if (index < 0) index = totalImages - 1;
      if (index >= totalImages) index = 0;
      currentIndex = index;

      var targetThumb = thumbs[currentIndex];
      var newSrc = targetThumb ? targetThumb.getAttribute('data-image-src') : null;
      if (!newSrc) return;

      if (animate) {
        displayImg.style.opacity = '0.35';
        displayImg.style.transform = 'scale(0.97)';
        setTimeout(function () {
          displayImg.src = newSrc;
          displayImg.style.opacity = '1';
          displayImg.style.transform = 'scale(1)';
        }, 120);
      } else {
        displayImg.src = newSrc;
      }

      if (currentBadge) {
        currentBadge.textContent = String(currentIndex + 1);
      }

      thumbs.forEach(function (th, idx) {
        var isActive = idx === currentIndex;
        th.setAttribute('aria-selected', isActive ? 'true' : 'false');
        if (isActive) {
          th.classList.add('border-[#1B5FA8]', 'bg-sky-50/50', 'shadow-xs');
          th.classList.remove('border-slate-200/80', 'bg-white', 'opacity-70');
          th.scrollIntoView({ behavior: 'smooth', block: 'nearest', inline: 'center' });
        } else {
          th.classList.remove('border-[#1B5FA8]', 'bg-sky-50/50', 'shadow-xs');
          th.classList.add('border-slate-200/80', 'bg-white', 'opacity-70');
        }
      });
    }

    // Thumbnail Clicks
    thumbs.forEach(function (thumb, idx) {
      thumb.addEventListener('click', function () {
        setActiveImage(idx, true);
      });
    });

    // Arrow Nav (RTL Aware)
    if (nextBtn) {
      nextBtn.addEventListener('click', function (e) {
        e.preventDefault();
        setActiveImage(currentIndex + 1, true);
      });
    }

    if (prevBtn) {
      prevBtn.addEventListener('click', function (e) {
        e.preventDefault();
        setActiveImage(currentIndex - 1, true);
      });
    }

    // Touch Swipe Support for Mobile
    var touchStartX = 0;
    var touchStartY = 0;

    galleryMain.addEventListener('touchstart', function (e) {
      if (e.changedTouches && e.changedTouches.length > 0) {
        touchStartX = e.changedTouches[0].clientX;
        touchStartY = e.changedTouches[0].clientY;
      }
    }, { passive: true });

    galleryMain.addEventListener('touchend', function (e) {
      if (!e.changedTouches || e.changedTouches.length === 0) return;
      var diffX = e.changedTouches[0].clientX - touchStartX;
      var diffY = e.changedTouches[0].clientY - touchStartY;

      // Ensure horizontal swipe
      if (Math.abs(diffX) > 40 && Math.abs(diffX) > Math.abs(diffY)) {
        if (diffX < 0) {
          setActiveImage(currentIndex + 1, true);
        } else {
          setActiveImage(currentIndex - 1, true);
        }
      }
    }, { passive: true });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', initProductGallery);
  } else {
    initProductGallery();
  }
})();
