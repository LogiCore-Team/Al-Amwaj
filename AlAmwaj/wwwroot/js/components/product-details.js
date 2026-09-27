/**
 * Product Details Page Interactions
 * - Interactive Quantity Stepper synchronized with Add to Cart CTA
 * - Share Product via Web Share API or Clipboard Copy
 */
(function () {
  "use strict";

  function initQuantityStepper() {
    var stepper = document.querySelector("[data-quantity-stepper]");
    if (!stepper) return;

    var decBtn = stepper.querySelector("[data-quantity-decrease]");
    var incBtn = stepper.querySelector("[data-quantity-increase]");
    var input = stepper.querySelector("[data-quantity-input]");
    var addBtn = document.querySelector("[data-add-to-order]");

    if (!input || !addBtn) return;

    function updateValue(val) {
      var num = parseInt(val, 10);
      if (isNaN(num) || num < 1) num = 1;
      if (num > 99) num = 99;

      input.value = String(num);
      addBtn.setAttribute("data-product-quantity", String(num));

      if (decBtn) {
        decBtn.disabled = num <= 1;
        decBtn.setAttribute("aria-disabled", num <= 1 ? "true" : "false");
      }
    }

    if (decBtn) {
      decBtn.addEventListener("click", function (e) {
        e.preventDefault();
        var current = parseInt(input.value, 10) || 1;
        updateValue(current - 1);
      });
    }

    if (incBtn) {
      incBtn.addEventListener("click", function (e) {
        e.preventDefault();
        var current = parseInt(input.value, 10) || 1;
        updateValue(current + 1);
      });
    }

    input.addEventListener("change", function () {
      updateValue(input.value);
    });

    input.addEventListener("input", function () {
      var val = input.value.replace(/[^0-9]/g, "");
      if (val) {
        updateValue(val);
      }
    });

    // Initial sync
    updateValue(input.value || 1);
  }

  function initShareButton() {
    var shareBtns = document.querySelectorAll("[data-share-product]");
    if (!shareBtns || !shareBtns.length) return;

    shareBtns.forEach(function (shareBtn) {
      shareBtn.addEventListener("click", function (e) {
        e.preventDefault();
        var title = document.title || "متجر الأمواج للمعدات البحرية";
        var url = window.location.href;

        if (navigator.share) {
          navigator.share({
            title: title,
            url: url
          }).catch(function () {});
        } else if (navigator.clipboard) {
          navigator.clipboard.writeText(url).then(function () {
            var label = shareBtn.querySelector("[data-share-label]");
            if (label) {
              var orig = label.textContent;
              label.textContent = "تم نسخ الرابط ✓";
              setTimeout(function () {
                label.textContent = orig;
              }, 2500);
            }
          });
        }
      });
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", function () {
      initQuantityStepper();
      initShareButton();
    });
  } else {
    initQuantityStepper();
    initShareButton();
  }
})();
