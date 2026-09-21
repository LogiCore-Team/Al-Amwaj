(function () {
    "use strict";

    var dialogs = Array.prototype.slice.call(document.querySelectorAll("dialog[data-admin-dialog]"));
    var activeTrigger = new WeakMap();

    function focusableElements(dialog) {
        return Array.prototype.slice.call(dialog.querySelectorAll(
            'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
        )).filter(function (element) {
            return !element.hidden && element.getAttribute("aria-hidden") !== "true";
        });
    }

    function openDialog(dialog, trigger) {
        if (dialog.open) return;
        activeTrigger.set(dialog, trigger);
        dialog.showModal();

        var initialFocus = dialog.querySelector("[data-admin-dialog-initial-focus]");
        window.requestAnimationFrame(function () {
            initialFocus?.focus();
        });
    }

    function closeDialog(dialog) {
        if (dialog.open) dialog.close();
    }

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest?.("[data-admin-dialog-open]");
        if (!trigger) return;

        var targetId = trigger.getAttribute("data-admin-dialog-open");
        var dialog = targetId ? document.getElementById(targetId) : null;
        if (!(dialog instanceof HTMLDialogElement)) return;

        event.preventDefault();
        openDialog(dialog, trigger);
    });

    dialogs.forEach(function (dialog) {
        var form = dialog.querySelector("[data-admin-dialog-form]");
        var confirmButton = dialog.querySelector("[data-admin-dialog-confirm]");
        var closeButtons = dialog.querySelectorAll("[data-admin-dialog-close]");

        closeButtons.forEach(function (button) {
            button.addEventListener("click", function () {
                closeDialog(dialog);
            });
        });

        dialog.addEventListener("cancel", function (event) {
            event.preventDefault();
            closeDialog(dialog);
        });

        dialog.addEventListener("click", function (event) {
            if (event.target === dialog && form?.dataset.adminSubmitting !== "true") {
                closeDialog(dialog);
            }
        });

        dialog.addEventListener("keydown", function (event) {
            if (event.key !== "Tab") return;

            var items = focusableElements(dialog);
            if (!items.length) {
                event.preventDefault();
                return;
            }

            var first = items[0];
            var last = items[items.length - 1];
            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                first.focus();
            }
        });

        dialog.addEventListener("close", function () {
            if (form) {
                form.dataset.adminSubmitting = "false";
                form.setAttribute("aria-busy", "false");
            }
            if (confirmButton && Object.prototype.hasOwnProperty.call(confirmButton.dataset, "adminWasDisabled")) {
                confirmButton.disabled = confirmButton.dataset.adminWasDisabled === "true";
                delete confirmButton.dataset.adminWasDisabled;
                var label = confirmButton.querySelector("[data-admin-button-label]");
                if (label?.dataset.adminOriginalLabel) {
                    label.textContent = label.dataset.adminOriginalLabel;
                    delete label.dataset.adminOriginalLabel;
                }
            }

            var trigger = activeTrigger.get(dialog);
            if (trigger instanceof HTMLElement && trigger.isConnected) trigger.focus();
            activeTrigger.delete(dialog);
        });

        form?.addEventListener("submit", function (event) {
            if (form.dataset.adminSubmitting === "true") {
                event.preventDefault();
                return;
            }

            if (!form.checkValidity()) return;

            form.dataset.adminSubmitting = "true";
            form.setAttribute("aria-busy", "true");
            if (confirmButton) {
                confirmButton.dataset.adminWasDisabled = confirmButton.disabled ? "true" : "false";
                confirmButton.disabled = true;
                var label = confirmButton.querySelector("[data-admin-button-label]");
                var pendingLabel = confirmButton.dataset.adminPendingLabel;
                if (label && pendingLabel) {
                    label.dataset.adminOriginalLabel = label.textContent;
                    label.textContent = pendingLabel;
                }
            }
        });
    });
})();
