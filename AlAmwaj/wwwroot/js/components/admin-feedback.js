(function () {
    "use strict";

    var messages = Array.prototype.slice.call(document.querySelectorAll("[data-admin-feedback]"));

    function hideMessage(message) {
        if (message.dataset.adminClosing === "true") return;
        message.dataset.adminClosing = "true";
        message.classList.add("is-leaving");

        window.setTimeout(function () {
            message.hidden = true;
            message.remove();
        }, 200);
    }

    messages.forEach(function (message) {
        var dismissButton = message.querySelector("[data-admin-feedback-dismiss]");
        var actionForm = message.querySelector("[data-admin-feedback-action-form]");
        var actionButton = actionForm?.querySelector("[data-admin-feedback-action-submit]");
        var timeout = Number.parseInt(message.dataset.adminFeedbackTimeout || "0", 10);
        var remaining = Number.isFinite(timeout) && timeout > 0 ? timeout : 0;
        var timer = null;
        var startedAt = 0;

        function pauseTimer() {
            if (!timer) return;
            window.clearTimeout(timer);
            timer = null;
            remaining -= Date.now() - startedAt;
        }

        function startTimer() {
            if (timer || remaining <= 0 || message.hidden) return;
            startedAt = Date.now();
            timer = window.setTimeout(function () {
                timer = null;
                hideMessage(message);
            }, remaining);
        }

        dismissButton?.addEventListener("click", function () {
            pauseTimer();
            hideMessage(message);
        });

        actionForm?.addEventListener("submit", function (event) {
            if (actionForm.dataset.adminSubmitting === "true") {
                event.preventDefault();
                return;
            }

            actionForm.dataset.adminSubmitting = "true";
            actionForm.setAttribute("aria-busy", "true");
            if (actionButton) {
                actionButton.disabled = true;
                var label = actionButton.querySelector("[data-admin-button-label]");
                var pendingLabel = actionButton.dataset.adminPendingLabel;
                if (label && pendingLabel) label.textContent = pendingLabel;
            }
        });

        message.addEventListener("pointerenter", pauseTimer);
        message.addEventListener("pointerleave", startTimer);
        message.addEventListener("focusin", pauseTimer);
        message.addEventListener("focusout", function (event) {
            if (!(event.relatedTarget instanceof Node) || !message.contains(event.relatedTarget)) startTimer();
        });

        startTimer();
    });
})();
