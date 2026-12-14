// Preserve the scroll position of each page during same-tab navigation.
(function () {
    "use strict";

    const storagePrefix = "helpdesk:scroll:";
    const pageKey = storagePrefix + window.location.pathname + window.location.search;
    let restored = false;
    let saveFrame = 0;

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

        const targetX = Math.max(0, position.x);
        const targetY = Math.max(0, position.y);

        function applyPosition() {
            window.scrollTo(targetX, targetY);
        }

        // Restore after the page is laid out, then retry after load in case images or
        // other page resources change the document height.
        applyPosition();
        window.requestAnimationFrame(function () {
            applyPosition();
            window.setTimeout(applyPosition, 100);
            window.setTimeout(applyPosition, 400);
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

    window.addEventListener("load", function () {
        if (restored) {
            restorePosition();
        }
    }, { once: true });
})();
