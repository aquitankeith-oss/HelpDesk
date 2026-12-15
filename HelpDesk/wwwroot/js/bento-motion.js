/**
 * HelpDesk — Soft Bento-Grid Cursor/Drag Micro-Interactions & Global Processing State
 */
(function () {
    "use strict";

    function initBentoCardMotion() {
        if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;

        const selector = [
            ".hd-page-content .card",
            ".hd-page-content .analytics-panel",
            ".hd-page-content .stat-card",
            ".landing-page .feature-card",
            ".landing-page .workflow-step",
            ".landing-page .about-detail-panel",
            ".bento-contact-card",
            ".auth-form-panel"
        ].join(",");

        document.querySelectorAll(selector).forEach(function (card) {
            if (card.dataset.bentoBound === "1") return;
            card.dataset.bentoBound = "1";
            card.classList.add("bento-interactive");

            let isPointerDown = false;
            let startX = 0;
            let startY = 0;

            card.addEventListener("pointermove", function (e) {
                const rect = card.getBoundingClientRect();
                if (!rect.width || !rect.height) return;

                const relX = (e.clientX - rect.left) / rect.width - 0.5;
                const relY = (e.clientY - rect.top) / rect.height - 0.5;

                const rotateX = (-relY * 2.0).toFixed(2);
                const rotateY = (relX * 2.0).toFixed(2);

                if (isPointerDown && !e.target.closest("input, textarea, select, button, a, label")) {
                    const dragX = Math.max(-8, Math.min(8, (e.clientX - startX) * 0.16));
                    const dragY = Math.max(-8, Math.min(8, (e.clientY - startY) * 0.16));
                    card.classList.add("bento-is-dragging");
                    card.style.transform = `translate3d(${dragX.toFixed(1)}px, ${dragY.toFixed(1)}px, 0) perspective(900px) rotateX(${rotateX}deg) rotateY(${rotateY}deg) scale(1.008)`;
                } else {
                    card.style.transform = `translateY(-2px) perspective(900px) rotateX(${rotateX}deg) rotateY(${rotateY}deg)`;
                }
            });

            card.addEventListener("pointerdown", function (e) {
                if (e.button !== 0 || e.target.closest("input, textarea, select, button, a, label")) return;
                isPointerDown = true;
                startX = e.clientX;
                startY = e.clientY;
            });

            function resetCard() {
                isPointerDown = false;
                card.classList.remove("bento-is-dragging");
                card.style.transform = "";
            }

            card.addEventListener("pointerup", resetCard);
            card.addEventListener("pointercancel", resetCard);
            card.addEventListener("pointerleave", resetCard);
        });
    }

    function markButtonProcessing(btn) {
        if (!btn || btn.classList.contains("is-processing") || btn.disabled) return;
        if (btn.hasAttribute("data-bs-dismiss") || btn.hasAttribute("data-toggle-password")) return;

        btn.dataset.bentoOrigHtml = btn.innerHTML;
        btn.classList.add("is-processing");
        btn.disabled = true;
        btn.setAttribute("aria-busy", "true");
        document.body.classList.add("is-submitting");

        const loadingLabel = btn.getAttribute("data-loading-text") || "Processing...";
        btn.innerHTML =
            '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span>' +
            "<span>" + loadingLabel + "</span>";
    }

    function initGlobalProcessingFeedback() {
        document.addEventListener("submit", function (event) {
            const form = event.target;
            if (!form || !(form instanceof HTMLFormElement)) return;

            setTimeout(function () {
                if (event.defaultPrevented) return;
                const submitter =
                    (event.submitter instanceof HTMLElement ? event.submitter : null) ||
                    form.querySelector('button[type="submit"], input[type="submit"]');
                if (submitter) {
                    markButtonProcessing(submitter);
                }
            }, 0);
        });

        document.addEventListener("click", function (event) {
            const btn = event.target.closest("[data-processing-button]");
            if (!btn) return;
            setTimeout(function () {
                if (!event.defaultPrevented) {
                    markButtonProcessing(btn);
                }
            }, 0);
        });

        window.addEventListener("pageshow", function () {
            document.body.classList.remove("is-submitting");
            document.querySelectorAll(".btn.is-processing, button.is-processing").forEach(function (btn) {
                if (btn.dataset.bentoOrigHtml) {
                    btn.innerHTML = btn.dataset.bentoOrigHtml;
                    delete btn.dataset.bentoOrigHtml;
                }
                btn.classList.remove("is-processing");
                btn.disabled = false;
                btn.removeAttribute("aria-busy");
            });
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        initBentoCardMotion();
        initGlobalProcessingFeedback();
    });
})();
