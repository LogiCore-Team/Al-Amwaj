(function () {
    "use strict";

    var form = document.querySelector("[data-dashboard-sync-form]");
    if (!form) return;

    form.addEventListener("submit", function () {
        var button = form.querySelector("[data-dashboard-sync-button]");
        var label = form.querySelector("[data-dashboard-sync-label]");
        if (!button || button.disabled) return;

        button.disabled = true;
        button.setAttribute("aria-busy", "true");
        if (label) label.textContent = "جاري المزامنة...";
    });
})();
