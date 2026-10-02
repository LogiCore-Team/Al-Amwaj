(function () {
    "use strict";

    var page = document.querySelector("[data-admin-categories-page]");
    if (!page) return;

    var pageSize = page.querySelector("[data-admin-page-size]");
    if (pageSize) {
        pageSize.addEventListener("change", function () {
            if (pageSize.form) pageSize.form.submit();
        });
    }

    var fallbackImage = page.dataset.fallbackImage || "/images/amwaj-placeholder.webp";

    page.querySelectorAll("[data-admin-category-image]").forEach(function (image) {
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

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest?.("[data-admin-category-delete]");
        if (!trigger || !page.contains(trigger)) return;

        var dialogId = trigger.getAttribute("data-admin-dialog-open");
        var dialog = dialogId ? document.getElementById(dialogId) : null;
        if (!(dialog instanceof HTMLDialogElement)) return;

        var categoryId = trigger.dataset.categoryId || "";
        var categoryName = trigger.dataset.categoryName || "هذا التصنيف";
        var entityField = dialog.querySelector("[data-admin-dialog-entity-field]");
        var description = dialog.querySelector("[data-admin-dialog-description]");

        if (entityField) entityField.value = categoryId;
        if (description) {
            description.textContent = "هل تريد بالتأكيد حذف تصنيف «" + categoryName + "» نهائياً؟ لا يمكن التراجع عن هذا الإجراء.";
        }
    }, true);

    page.dataset.adminPageReady = "true";
})();
