(function () {
    "use strict";

    var desktopQuery = window.matchMedia("(min-width: 1024px)");
    var sidebar = document.querySelector("[data-admin-sidebar]");
    var backdrop = document.querySelector("[data-admin-sidebar-backdrop]");
    var openButton = document.querySelector("[data-admin-sidebar-open]");
    var collapseButton = document.querySelector("[data-admin-sidebar-collapse]");
    var userMenu = document.querySelector("[data-admin-user-menu]");
    var userTrigger = document.querySelector("[data-admin-user-trigger]");
    var userPanel = document.querySelector("[data-admin-user-panel]");
    var adaptivePager = document.querySelector("[data-admin-adaptive-pager]");
    var mobilePagerQuery = window.matchMedia("(max-width: 767.98px)");
    var lastSidebarTrigger = null;
    var collapseStorageKey = "al-amwaj-admin-sidebar-collapsed";
    var pageSizeReloadPending = false;

    function focusableElements(container) {
        return Array.prototype.slice.call(container.querySelectorAll(
            'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
        )).filter(function (element) {
            return !element.hidden && element.getAttribute("aria-hidden") !== "true";
        });
    }

    function setMobileSidebar(open) {
        if (!sidebar || desktopQuery.matches) return;

        sidebar.dataset.open = open ? "true" : "false";
        sidebar.setAttribute("aria-hidden", open ? "false" : "true");
        document.body.classList.toggle("is-navigation-open", open);

        if (openButton) {
            openButton.setAttribute("aria-expanded", open ? "true" : "false");
        }

        if (backdrop) {
            backdrop.hidden = !open;
            window.requestAnimationFrame(function () {
                backdrop.classList.toggle("is-visible", open);
            });
        }

        if (open) {
            lastSidebarTrigger = document.activeElement;
            var items = focusableElements(sidebar);
            if (items.length) items[0].focus();
        } else if (lastSidebarTrigger instanceof HTMLElement) {
            lastSidebarTrigger.focus();
            lastSidebarTrigger = null;
        }
    }

    function setDesktopCollapsed(collapsed, persist) {
        if (!sidebar || !desktopQuery.matches) return;

        sidebar.dataset.collapsed = collapsed ? "true" : "false";
        document.body.classList.toggle("is-sidebar-collapsed", collapsed);

        if (collapseButton) {
            collapseButton.setAttribute("aria-expanded", collapsed ? "false" : "true");
            collapseButton.setAttribute("aria-label", collapsed ? "توسيع القائمة الجانبية" : "طي القائمة الجانبية");
            collapseButton.setAttribute("title", collapsed ? "توسيع القائمة الجانبية" : "طي القائمة الجانبية");
        }

        if (persist) {
            try {
                window.localStorage.setItem(collapseStorageKey, collapsed ? "1" : "0");
            } catch (_) {
                // The visual preference remains optional when storage is unavailable.
            }
        }
    }

    function closeUserMenu(returnFocus) {
        if (!userPanel || !userTrigger) return;
        userPanel.hidden = true;
        userTrigger.setAttribute("aria-expanded", "false");
        if (returnFocus) userTrigger.focus();
    }

    function syncForViewport() {
        if (!sidebar) return;

        if (desktopQuery.matches) {
            sidebar.dataset.open = "false";
            sidebar.setAttribute("aria-hidden", "false");
            document.body.classList.remove("is-navigation-open");
            if (backdrop) {
                backdrop.classList.remove("is-visible");
                backdrop.hidden = true;
            }

            var collapsed = false;
            try {
                collapsed = window.localStorage.getItem(collapseStorageKey) === "1";
            } catch (_) {
                collapsed = false;
            }
            setDesktopCollapsed(collapsed, false);
        } else {
            sidebar.dataset.collapsed = "false";
            document.body.classList.remove("is-sidebar-collapsed");
            sidebar.setAttribute("aria-hidden", sidebar.dataset.open === "true" ? "false" : "true");
        }
    }

    function syncAdaptivePageSize() {
        if (!adaptivePager || pageSizeReloadPending) return;

        var mobileSize = Number.parseInt(adaptivePager.dataset.adminMobilePageSize || "5", 10);
        var desktopSize = Number.parseInt(adaptivePager.dataset.adminDesktopPageSize || "10", 10);
        var currentSize = Number.parseInt(adaptivePager.dataset.adminCurrentPageSize || "0", 10);
        var targetSize = mobilePagerQuery.matches ? mobileSize : desktopSize;

        if (!Number.isInteger(targetSize) || targetSize < 1 || currentSize === targetSize) return;

        var targetUrl = new URL(window.location.href);
        targetUrl.searchParams.set("pageSize", String(targetSize));
        pageSizeReloadPending = true;
        window.location.replace(targetUrl.toString());
    }

    openButton?.addEventListener("click", function () {
        setMobileSidebar(sidebar?.dataset.open !== "true");
    });

    collapseButton?.addEventListener("click", function () {
        if (desktopQuery.matches) {
            setDesktopCollapsed(sidebar?.dataset.collapsed !== "true", true);
        } else {
            setMobileSidebar(false);
        }
    });

    backdrop?.addEventListener("click", function () {
        setMobileSidebar(false);
    });

    sidebar?.addEventListener("click", function (event) {
        if (!desktopQuery.matches && event.target.closest("a[href]")) {
            setMobileSidebar(false);
        }
    });

    userTrigger?.addEventListener("click", function () {
        if (!userPanel) return;
        var willOpen = userPanel.hidden;
        userPanel.hidden = !willOpen;
        userTrigger.setAttribute("aria-expanded", willOpen ? "true" : "false");
        if (willOpen) {
            var items = focusableElements(userPanel);
            if (items.length) items[0].focus();
        }
    });

    document.addEventListener("click", function (event) {
        if (userMenu && !userMenu.contains(event.target)) closeUserMenu(false);
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            if (sidebar?.dataset.open === "true" && !desktopQuery.matches) {
                event.preventDefault();
                setMobileSidebar(false);
                return;
            }
            if (userPanel && !userPanel.hidden) {
                event.preventDefault();
                closeUserMenu(true);
            }
        }

        if (event.key === "Tab" && sidebar?.dataset.open === "true" && !desktopQuery.matches) {
            var items = focusableElements(sidebar);
            if (!items.length) return;
            var first = items[0];
            var last = items[items.length - 1];

            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                first.focus();
            }
            return;
        }

        if (event.key === "Tab" && userPanel && !userPanel.hidden) {
            var userItems = focusableElements(userPanel);
            if (!userItems.length) {
                event.preventDefault();
                return;
            }

            var firstUserItem = userItems[0];
            var lastUserItem = userItems[userItems.length - 1];
            if (event.shiftKey && document.activeElement === firstUserItem) {
                event.preventDefault();
                lastUserItem.focus();
            } else if (!event.shiftKey && document.activeElement === lastUserItem) {
                event.preventDefault();
                firstUserItem.focus();
            }
        }
    });

    if (typeof desktopQuery.addEventListener === "function") {
        desktopQuery.addEventListener("change", syncForViewport);
    } else {
        desktopQuery.addListener(syncForViewport);
    }

    if (typeof mobilePagerQuery.addEventListener === "function") {
        mobilePagerQuery.addEventListener("change", syncAdaptivePageSize);
    } else {
        mobilePagerQuery.addListener(syncAdaptivePageSize);
    }

    syncForViewport();
    syncAdaptivePageSize();
})();
