// Preserve the scroll position of each page during same-tab navigation.
(function () {
    "use strict";

    const storagePrefix = "helpdesk:scroll:";
    const pageKey = storagePrefix + window.location.pathname + window.location.search;
    let restored = false;
    let saveFrame = 0;

    // Disable smooth scrolling so restoring a saved position never animates across the page.
    document.documentElement.style.scrollBehavior = "auto";

    // Use our per-page saved positions instead of the browser's single history position.
    if ("scrollRestoration" in window.history) {
        window.history.scrollRestoration = "manual";
    }

    function savePosition() {
        if (!restored) {
            return;
        }

        try {
            sessionStorage.setItem(pageKey, JSON.stringify({
                x: window.scrollX,
                y: window.scrollY
            }));
        } catch (error) {
            // Scroll restoration is an enhancement; browsing must still work if storage is unavailable.
        }
    }

    function scheduleSave() {
        if (saveFrame) {
            return;
        }

        saveFrame = window.requestAnimationFrame(function () {
            saveFrame = 0;
            savePosition();
        });
    }

    function restorePosition() {
        if (restored) {
            return;
        }

        restored = true;

        // Let normal in-page anchor navigation take precedence.
        if (window.location.hash) {
            return;
        }

        let position;

        try {
            position = JSON.parse(sessionStorage.getItem(pageKey) || "null");
        } catch (error) {
            return;
        }

        if (!position ||
            !Number.isFinite(position.x) ||
            !Number.isFinite(position.y)) {
            return;
        }

        // Restore once, immediately, without smooth scrolling or delayed corrective jumps.
        window.scrollTo({
            left: Math.max(0, position.x),
            top: Math.max(0, position.y),
            behavior: "instant"
        });
    }

    window.addEventListener("scroll", scheduleSave, { passive: true });
    window.addEventListener("pagehide", savePosition);
    window.addEventListener("beforeunload", savePosition);

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", restorePosition, { once: true });
    } else {
        restorePosition();
    }
})();
