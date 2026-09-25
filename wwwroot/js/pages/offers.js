/**
 * Al-Amwaj (محلات الأمواج) — Storefront Offers Interactive Script
 * Pure Vanilla JS adhering to DESIGN-SYSTEM.md & AGENTS.md
 */

document.addEventListener("DOMContentLoaded", function () {
    const filterForm = document.querySelector(".offers-filter-panel form");
    if (filterForm) {
        const selects = filterForm.querySelectorAll("select");
        selects.forEach(sel => {
            sel.addEventListener("change", function () {
                filterForm.submit();
            });
        });
    }
});
