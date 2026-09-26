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

    page.querySelectorAll("[data-admin-category-image]").forEach(function (image) {
        image.addEventListener("error", function () {
            var fallback = image.nextElementSibling;
            image.hidden = true;
            if (fallback?.matches("[data-admin-category-image-fallback]")) {
                fallback.hidden = false;
            }
        }, { once: true });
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
