(function () {
    "use strict";

    var page = document.querySelector("[data-admin-products-page]");
    if (!page) return;

    var fallbackImage = page.dataset.fallbackImage || "";

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest?.("[data-admin-product-delete]");
        if (!trigger || !page.contains(trigger)) return;

        var dialogId = trigger.getAttribute("data-admin-dialog-open");
        var dialog = dialogId ? document.getElementById(dialogId) : null;
        if (!(dialog instanceof HTMLDialogElement)) return;

        var productId = trigger.dataset.productId || "";
        var productName = trigger.dataset.productName || "هذا المنتج";
        var entityField = dialog.querySelector("[data-admin-dialog-entity-field]");
        var description = dialog.querySelector("[data-admin-dialog-description]");

        if (entityField) entityField.value = productId;
        if (description) {
            description.textContent = "هل تريد حذف «" + productName + "»؟ يمكنك التراجع عن الحذف خلال 24 ساعة.";
        }
    }, true);

    page.querySelectorAll("[data-admin-product-image]").forEach(function (image) {
        if (image.getAttribute("src") === fallbackImage) {
            image.classList.add("is-fallback");
        }

        image.addEventListener("error", function handleImageError() {
            image.removeEventListener("error", handleImageError);
            if (fallbackImage && image.getAttribute("src") !== fallbackImage) {
                image.setAttribute("src", fallbackImage);
                image.classList.add("is-fallback");
            }
        });
    });

    page.dataset.adminPageReady = "true";
})();
