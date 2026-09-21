(function () {
    "use strict";
    window.AdminProductForm?.initialize();
    var form = document.querySelector("[data-stock-adjustment]");
    if (!form) return;
    var size = form.querySelector("[data-adjustment-size]");
    var customField = form.querySelector("[data-custom-size-field]");
    var custom = form.querySelector("[data-custom-size]");
    var submitting = false;
    function sync() { var shown = size && size.value === "Custom"; if (customField) customField.hidden = !shown; if (custom) custom.required = Boolean(shown); }
    size?.addEventListener("change", sync);
    form.addEventListener("submit", function (event) {
        if (submitting) { event.preventDefault(); return; }
        if (form.checkValidity()) {
            submitting = true;
            var button = form.querySelector("button[type='submit']");
            if (button) button.disabled = true;
        }
    });
    window.addEventListener("pageshow", function () { submitting = false; var button = form.querySelector("button[type='submit']"); if (button) button.disabled = false; });
    sync();
}());
