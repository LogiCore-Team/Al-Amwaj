(function () {
    "use strict";

    var form = document.querySelector("[data-admin-auth-form]");
    if (!form) return;

    var submitButton = form.querySelector("[data-admin-auth-submit]");
    var submitLabel = form.querySelector("[data-admin-auth-submit-label]");
    var initialSubmitLabel = submitLabel?.textContent || "";
    var initiallyDisabled = submitButton?.disabled === true;

    function setPending(pending) {
        form.dataset.adminSubmitting = pending ? "true" : "false";
        form.setAttribute("aria-busy", pending ? "true" : "false");

        if (!submitButton) return;
        submitButton.disabled = pending || initiallyDisabled;
        if (submitLabel) {
            submitLabel.textContent = pending
                ? (submitButton.dataset.adminPendingLabel || initialSubmitLabel)
                : initialSubmitLabel;
        }
    }

    function focusServerValidationSummary() {
        var summary = form.querySelector("[data-admin-auth-validation-summary].validation-summary-errors");
        if (!summary || !summary.textContent.trim()) return;
        summary.focus();
    }

    form.addEventListener("invalid", function (event) {
        if (event.target instanceof HTMLElement) {
            event.target.setAttribute("aria-invalid", "true");
        }
    }, true);

    form.addEventListener("input", function (event) {
        if (event.target instanceof HTMLInputElement && event.target.validity.valid) {
            event.target.removeAttribute("aria-invalid");
        }
    });

    form.addEventListener("submit", function (event) {
        if (form.dataset.adminSubmitting === "true") {
            event.preventDefault();
            return;
        }

        if (!form.checkValidity()) return;
        setPending(true);
    });

    window.addEventListener("pageshow", function () {
        setPending(false);
    });

    focusServerValidationSummary();
})();
