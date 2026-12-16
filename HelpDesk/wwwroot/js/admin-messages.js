document.addEventListener("DOMContentLoaded", function () {
    const pageEl = document.querySelector("[data-messages-page]");
    if (!(pageEl instanceof HTMLElement)) return;

    const form = document.querySelector("[data-messages-search-form]");
    const input = document.querySelector("[data-messages-search]");
    const list = document.querySelector("[data-messages-list]");
    const empty = document.querySelector("[data-messages-empty]");

    if (input instanceof HTMLInputElement && list instanceof HTMLElement) {
        const items = Array.from(list.querySelectorAll("[data-message-item]"));

        function filterMessages() {
            const term = input.value.trim().toLowerCase();
            let visibleCount = 0;

            items.forEach((node) => {
                if (!(node instanceof HTMLElement)) return;
                const haystack = (node.getAttribute("data-search-text") || "").toLowerCase();
                const match = !term || haystack.includes(term);
                node.hidden = !match;
                if (match) visibleCount++;
            });

            if (empty instanceof HTMLElement) {
                empty.hidden = visibleCount > 0;
            }
        }

        input.addEventListener("input", filterMessages);
        form?.addEventListener("submit", function (e) {
            e.preventDefault();
            filterMessages();
        });
    }

    const bs = /** @type {any} */ (globalThis).bootstrap;
    if (!bs || !bs.Modal) return;

    const readerEl = document.getElementById("messageReaderModal");
    const confirmEl = document.getElementById("markReadConfirmModal");
    if (!readerEl || !confirmEl) return;

    [readerEl, confirmEl].forEach((el) => {
        if (el.parentElement !== document.body) {
            document.body.appendChild(el);
        }
    });

    const readerModal = bs.Modal.getOrCreateInstance(readerEl);
    const confirmModal = bs.Modal.getOrCreateInstance(confirmEl);

    const unreadOnly = pageEl.dataset.unreadOnly === "true";
    const currentPage = Number(pageEl.dataset.page || "1");
    const setReadUrl = pageEl.dataset.setReadUrl || "";
    const tokenInput = document.querySelector('#hdAntiForgeryForm input[name="__RequestVerificationToken"]');
    const antiForgeryToken = tokenInput instanceof HTMLInputElement ? tokenInput.value : "";

    /** @type {any} */
    let activeMsg = null;

    /** @type {string | null} */
    let pendingTransition = null;

    // Bootstrap adds .show only after the backdrop transition has started. Track
    // opening modals too, so cleanup cannot remove a backdrop during that window.
    let openModalCount = 0;
    document.querySelectorAll(".modal").forEach((modalEl) => {
        modalEl.addEventListener("show.bs.modal", () => {
            openModalCount++;
        });
        modalEl.addEventListener("hidden.bs.modal", () => {
            openModalCount = Math.max(0, openModalCount - 1);
        });
    });

    function cleanupStaleBackdropsIfNoModalOpen() {
        const anyOpen = openModalCount > 0 || document.querySelector(".modal.show");
        if (!anyOpen) {
            document.querySelectorAll(".modal-backdrop").forEach((b) => b.remove());
            document.body.classList.remove("modal-open");
            document.body.style.removeProperty("overflow");
            document.body.style.removeProperty("padding-right");
        }
    }

    function updateSidebarUnreadBadge(unreadCount) {
        const badge = document.querySelector("[data-unread-messages-badge]");
        if (!(badge instanceof HTMLElement)) return;
        badge.hidden = unreadCount <= 0;
        if (unreadCount > 0) {
            badge.setAttribute("aria-label", `${unreadCount} unread messages`);
        }
    }

    function handleModalHidden() {
        const transition = pendingTransition;
        pendingTransition = null;

        if (transition === "toReply") {
            replyModal.show();
        } else if (transition === "backToReader" && activeMsg) {
            readerModal.show();
        } else if (transition === "reload") {
            window.location.reload();
        } else {
            cleanupStaleBackdropsIfNoModalOpen();
        }
    }

    function formatMessageDate(utcValue) {
        if (!utcValue) return "";
        const date = new Date(`${utcValue}Z`);
        if (Number.isNaN(date.getTime())) return "";
        return new Intl.DateTimeFormat(undefined, {
            month: "short",
            day: "2-digit",
            year: "numeric",
            hour: "numeric",
            minute: "2-digit"
        }).format(date);
    }

    /** @param {HTMLElement} card */
    function getCardData(card) {
        return {
            id: card.dataset.messageId,
            subject: card.dataset.messageSubject || "Message",
            sender: card.dataset.messageSender || "Guest Visitor",
            email: card.dataset.messageEmail || "",
            date: formatMessageDate(card.dataset.messageDateUtc || ""),
            isRead: card.dataset.messageIsRead === "true",
            body: card.dataset.messageBody || ""
        };
    }

    /** @param {any} msg */
    function openReader(msg) {
        activeMsg = msg;

        const titleEl = document.getElementById("messageReaderTitle");
        const senderEl = document.getElementById("readerSender");
        const emailEl = document.getElementById("readerEmail");
        const dateEl = document.getElementById("readerDate");
        const bodyEl = document.getElementById("readerBody");
        const badge = document.getElementById("readerStatusBadge");
        const labelEl = document.getElementById("markReadBtnLabel");
        const feedback = document.getElementById("readerFeedback");
        const toggleBtn = document.getElementById("openMarkReadConfirmBtn");

        if (titleEl) titleEl.textContent = msg.subject;
        if (senderEl) senderEl.textContent = msg.sender;
        if (emailEl) emailEl.textContent = msg.email;
        if (dateEl) dateEl.textContent = msg.date;
        if (bodyEl) bodyEl.textContent = msg.body;

        if (badge) {
            badge.textContent = msg.isRead ? "Read" : "Unread";
            badge.className = "badge " + (msg.isRead ? "text-bg-secondary" : "text-bg-primary");
        }

        if (labelEl) {
            labelEl.textContent = msg.isRead ? "Mark as unread" : "Mark as read";
        }

        if (toggleBtn instanceof HTMLButtonElement) {
            toggleBtn.disabled = false;
        }

        if (feedback) {
            feedback.classList.add("d-none");
            feedback.textContent = "";
        }

        pendingTransition = null;
        readerModal.show();
    }

    document.querySelectorAll("[data-delete-form]").forEach((delForm) => {
        delForm.addEventListener("click", (e) => e.stopPropagation());
    });

    document.querySelectorAll("[data-message-preview]").forEach((node) => {
        if (!(node instanceof HTMLElement)) return;
        node.addEventListener("click", () => openReader(getCardData(node)));
        node.addEventListener("keydown", (e) => {
            const ke = /** @type {KeyboardEvent} */ (e);
            if (ke.key === "Enter" || ke.key === " ") {
                ke.preventDefault();
                openReader(getCardData(node));
            }
        });
    });

    document.getElementById("openMarkReadConfirmBtn")?.addEventListener("click", async () => {
        if (!activeMsg) return;
        const targetRead = !activeMsg.isRead;

        const titleEl = document.getElementById("markReadConfirmTitle");
        const promptEl = document.getElementById("markReadPromptText");
        const subtextEl = document.getElementById("markReadSubtext");
        const fb = document.getElementById("markReadFeedback");
        const confirmBtn = document.getElementById("confirmMarkReadBtn");

        if (titleEl) titleEl.textContent = targetRead ? "Mark as read?" : "Mark as unread?";
        if (promptEl) {
            promptEl.textContent = targetRead
                ? "Confirm marking this visitor message as read."
                : "Confirm marking this visitor message as unread.";
        }
        if (subtextEl) subtextEl.textContent = `${activeMsg.subject} — ${activeMsg.sender}`;

        if (fb) {
            fb.classList.add("d-none");
            fb.textContent = "";
        }

        document.getElementById("markReadConfirmFooter")?.classList.remove("d-none");
        document.getElementById("markReadDoneFooter")?.classList.add("d-none");
        if (confirmBtn instanceof HTMLButtonElement) confirmBtn.disabled = false;

        pendingTransition = "toConfirm";
        readerModal.hide();
    });

    readerEl.addEventListener("hidden.bs.modal", () => {
        if (pendingTransition === "toConfirm") {
            pendingTransition = null;
            confirmModal.show();
        } else {
            cleanupStaleBackdropsIfNoModalOpen();
        }
    });

    document.getElementById("cancelMarkReadBtn")?.addEventListener("click", () => {
        pendingTransition = "backToReader";
        confirmModal.hide();
    });

    document.getElementById("confirmMarkReadBtn")?.addEventListener("click", async () => {
        if (!activeMsg) return;
        const targetRead = !activeMsg.isRead;
        const confirmBtn = document.getElementById("confirmMarkReadBtn");
        const fb = document.getElementById("markReadFeedback");
        const promptEl = document.getElementById("markReadPromptText");

        if (confirmBtn instanceof HTMLButtonElement) confirmBtn.disabled = true;
        if (fb) {
            fb.classList.add("d-none");
            fb.textContent = "";
        }

        try {
            const params = new URLSearchParams({
                id: activeMsg.id ?? "",
                isRead: String(targetRead),
                unreadOnly: String(unreadOnly),
                page: String(currentPage),
                __RequestVerificationToken: antiForgeryToken
            });

            const res = await fetch(setReadUrl, {
                method: "POST",
                headers: {
                    "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                    "X-Requested-With": "XMLHttpRequest"
                },
                body: params.toString()
            });

            if (!res.ok) throw new Error("Request failed");

            const data = await res.json().catch(() => ({}));
            if (typeof data.unreadCount === "number") {
                updateSidebarUnreadBadge(data.unreadCount);
            }

            activeMsg.isRead = targetRead;
            pendingTransition = "reload";
            confirmModal.hide();
        } catch {
            if (confirmBtn instanceof HTMLButtonElement) confirmBtn.disabled = false;
            if (fb) {
                fb.textContent = "Could not update the read status. Please try again.";
                fb.classList.remove("d-none");
            }
        }
    });

    readerEl.addEventListener("hidden.bs.modal", handleModalHidden);
    confirmEl.addEventListener("hidden.bs.modal", handleModalHidden);

    document.getElementById("openReplyModalBtn")?.addEventListener("click", () => {
        if (!activeMsg || !activeMsg.email.trim()) return;

        const originalSubject = activeMsg.subject.trim() || "Your HelpDesk inquiry";
        const replySubject = /^re:\s*/i.test(originalSubject)
            ? originalSubject
            : `Re: ${originalSubject}`;
        const replyBody = [
            `Hello ${activeMsg.sender || "there"},`,
            "",
            "",
            "----- Original message -----",
            activeMsg.body || "(No message content.)"
        ].join("\n");

        const gmailParams = new URLSearchParams({
            fs: "1",
            to: activeMsg.email.trim(),
            su: replySubject,
            body: replyBody,
            tf: "cm"
        });
        const gmailComposeUrl = `https://mail.google.com/mail/u/0/?${gmailParams.toString()}`;

        // Open Gmail directly from the click so the browser does not block the new tab.
        window.open(gmailComposeUrl, "_blank", "noopener,noreferrer");
    });
});
