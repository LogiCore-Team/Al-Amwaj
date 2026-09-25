(function () {
    "use strict";

    var forms = Array.prototype.slice.call(document.querySelectorAll("form[data-admin-validation-form]"));

    function submitControls(form) {
        return Array.prototype.slice.call(form.querySelectorAll(
            'button[type="submit"], input[type="submit"]'
        ));
    }

    function setPending(form, pending) {
        form.setAttribute("aria-busy", pending ? "true" : "false");
        form.dataset.adminSubmitting = pending ? "true" : "false";

        submitControls(form).forEach(function (control) {
            if (pending) {
                control.dataset.adminWasDisabled = control.disabled ? "true" : "false";
                control.disabled = true;

                var label = control.querySelector?.("[data-admin-button-label]");
                var pendingLabel = control.dataset.adminPendingLabel;
                if (label && pendingLabel) {
                    label.dataset.adminOriginalLabel = label.textContent;
                    label.textContent = pendingLabel;
                }
            } else if (Object.prototype.hasOwnProperty.call(control.dataset, "adminWasDisabled")) {
                control.disabled = control.dataset.adminWasDisabled === "true";
                delete control.dataset.adminWasDisabled;

                var savedLabel = control.querySelector?.("[data-admin-button-label]");
                if (savedLabel?.dataset.adminOriginalLabel) {
                    savedLabel.textContent = savedLabel.dataset.adminOriginalLabel;
                    delete savedLabel.dataset.adminOriginalLabel;
                }
            }
        });
    }

    function focusValidationSummary() {
        var summary = document.querySelector(
            "[data-admin-validation-summary].validation-summary-errors, .admin-validation-summary.validation-summary-errors"
        );

        if (!summary || !summary.textContent.trim()) return;
        summary.setAttribute("role", "alert");
        summary.setAttribute("tabindex", "-1");
        summary.focus();
    }

    forms.forEach(function (form) {
        form.addEventListener("invalid", function (event) {
            if (event.target instanceof HTMLElement) {
                event.target.setAttribute("aria-invalid", "true");
            }
        }, true);

        form.addEventListener("input", function (event) {
            if (event.target instanceof HTMLInputElement ||
                event.target instanceof HTMLSelectElement ||
                event.target instanceof HTMLTextAreaElement) {
                if (event.target.validity.valid) event.target.removeAttribute("aria-invalid");
            }
        });

        form.addEventListener("submit", function (event) {
            if (form.dataset.adminSubmitting === "true") {
                event.preventDefault();
                return;
            }

            if (!form.checkValidity()) return;
            setPending(form, true);
        });
    });

    window.addEventListener("pageshow", function () {
        forms.forEach(function (form) {
            setPending(form, false);
        });
    });

    focusValidationSummary();
})();
