(function () {
    "use strict";

    var form = document.querySelector("form[data-admin-category-form]");
    if (!form) return;

    var status = form.querySelector("[data-admin-form-status]");
    var imageInput = form.querySelector("[data-admin-image-input]");
    var imagePreview = form.querySelector("[data-admin-image-preview]");
    var baseline = snapshot(form);
    var isSubmitting = false;
    var previewUrl = null;

    function snapshot(targetForm) {
        return Array.prototype.slice.call(targetForm.elements)
            .filter(function (control) {
                return control.name && !control.disabled &&
                    control.type !== "hidden" && control.type !== "submit" &&
                    control.type !== "button" && control.type !== "reset";
            })
            .map(function (control) {
                if (control.type === "file") {
                    var file = control.files && control.files[0];
                    return file
                        ? control.name + "=" + [file.name, file.size, file.lastModified].join(":")
                        : control.name + "=";
                }

                if (control.type === "checkbox" || control.type === "radio") {
                    return control.name + "=" + (control.checked ? control.value : "");
                }

                return control.name + "=" + control.value;
            })
            .join("\u001f");
    }

    function isDirty() {
        return snapshot(form) !== baseline;
    }

    function updateDirtyState() {
        var dirty = isDirty();
        form.dataset.adminDirty = dirty ? "true" : "false";
        if (status) status.textContent = dirty ? "لديك تغييرات غير محفوظة." : "";
    }

    function releasePreviewUrl() {
        if (!previewUrl) return;
        URL.revokeObjectURL(previewUrl);
        previewUrl = null;
    }

    function restorePreview() {
        if (!imagePreview) return;
        releasePreviewUrl();
        imagePreview.src = imagePreview.dataset.adminImageOriginal || imagePreview.dataset.adminImageFallback;
    }

    if (imageInput && imagePreview) {
        imageInput.addEventListener("change", function () {
            var file = imageInput.files && imageInput.files[0];
            if (!file) {
                restorePreview();
                updateDirtyState();
                return;
            }

            releasePreviewUrl();
            previewUrl = URL.createObjectURL(file);
            imagePreview.src = previewUrl;
            imagePreview.alt = "معاينة الصورة المحددة";
            updateDirtyState();
        });

        imagePreview.addEventListener("error", function () {
            var fallback = imagePreview.dataset.adminImageFallback;
            if (fallback && imagePreview.src !== new URL(fallback, window.location.href).href) {
                releasePreviewUrl();
                imagePreview.src = fallback;
            }
        });
    }

    form.addEventListener("input", updateDirtyState);
    form.addEventListener("change", updateDirtyState);
    form.addEventListener("submit", function () {
        if (form.checkValidity()) isSubmitting = true;
    }, true);

    window.addEventListener("beforeunload", function (event) {
        if (!isSubmitting && isDirty()) {
            event.preventDefault();
            event.returnValue = "";
        }
    });

    window.addEventListener("pageshow", function () {
        isSubmitting = false;
        updateDirtyState();
    });

    updateDirtyState();
})();
