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
    const replyEl = document.getElementById("replyMessageModal");
    if (!readerEl || !confirmEl || !replyEl) return;

    [readerEl, confirmEl, replyEl].forEach((el) => {
        if (el.parentElement !== document.body) {
            document.body.appendChild(el);
        }
    });

    const readerModal = bs.Modal.getOrCreateInstance(readerEl);
    const confirmModal = bs.Modal.getOrCreateInstance(confirmEl);
    const replyModal = bs.Modal.getOrCreateInstance(replyEl);

    const unreadOnly = pageEl.dataset.unreadOnly === "true";
    const currentPage = Number(pageEl.dataset.page || "1");
    const setReadUrl = pageEl.dataset.setReadUrl || "";
    const replyUrl = pageEl.dataset.replyUrl || "";
    const tokenInput = document.querySelector('#hdAntiForgeryForm input[name="__RequestVerificationToken"]');
    const antiForgeryToken = tokenInput instanceof HTMLInputElement ? tokenInput.value : "";

    /** @type {any} */
    let activeMsg = null;

    /** @type {string | null} */
    let pendingTransition = null;

    function cleanupStaleBackdropsIfNoModalOpen() {
        const anyOpen = document.querySelector(".modal.show");
        if (!anyOpen) {
            document.querySelectorAll(".modal-backdrop").forEach((b) => b.remove());
            document.body.classList.remove("modal-open");
            document.body.style.removeProperty("overflow");
            document.body.style.removeProperty("padding-right");
        }
    }

    /** @param {HTMLElement} card */
    function getCardData(card) {
        return {
            id: card.dataset.messageId,
            subject: card.dataset.messageSubject || "Message",
            sender: card.dataset.messageSender || "Guest Visitor",
            email: card.dataset.messageEmail || "",
            date: card.dataset.messageDate || "",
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

    document.getElementById("openMarkReadConfirmBtn")?.addEventListener("click", () => {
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
        } else if (pendingTransition === "toReply") {
            pendingTransition = null;
            replyModal.show();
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
        fb?.classList.add("d-none");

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

            activeMsg.isRead = targetRead;
            if (promptEl) {
                promptEl.textContent = targetRead ? "Marked as read." : "Marked as unread.";
            }
            document.getElementById("markReadConfirmFooter")?.classList.add("d-none");
            document.getElementById("markReadDoneFooter")?.classList.remove("d-none");
        } catch {
            if (confirmBtn instanceof HTMLButtonElement) confirmBtn.disabled = false;
            if (fb) {
                fb.textContent = "Could not update the read status. Please try again.";
                fb.classList.remove("d-none");
            }
        }
    });

    document.getElementById("doneMarkReadReturnBtn")?.addEventListener("click", () => {
        pendingTransition = "reload";
        confirmModal.hide();
    });

    confirmEl.addEventListener("hidden.bs.modal", () => {
        if (pendingTransition === "backToReader" && activeMsg) {
            pendingTransition = null;
            readerModal.show();
        } else if (pendingTransition === "reload") {
            pendingTransition = null;
            window.location.reload();
        } else {
            cleanupStaleBackdropsIfNoModalOpen();
        }
    });

    document.getElementById("openReplyModalBtn")?.addEventListener("click", () => {
        if (!activeMsg) return;

        const toEl = document.getElementById("replyToEmail");
        const subjEl = document.getElementById("replySubjectText");
        const textarea = document.getElementById("replyTextarea");
        const fb = document.getElementById("replyFeedback");
        const sendBtnReset = document.getElementById("sendReplyBtn");

        if (toEl) toEl.textContent = activeMsg.email;
        if (subjEl) subjEl.textContent = `Re: ${activeMsg.subject}`;
        if (textarea instanceof HTMLTextAreaElement) {
            textarea.value = `Hello ${activeMsg.sender},\n\n`;
        }

        if (fb) {
            fb.classList.add("d-none");
            fb.textContent = "";
        }

        document.getElementById("replyComposeFields")?.classList.remove("d-none");
        document.getElementById("replyDoneState")?.classList.add("d-none");
        document.getElementById("replyComposeFooter")?.classList.remove("d-none");
        document.getElementById("replyDoneFooter")?.classList.add("d-none");

        if (sendBtnReset instanceof HTMLButtonElement) sendBtnReset.disabled = false;

        pendingTransition = "toReply";
        readerModal.hide();
    });

    replyEl.addEventListener("shown.bs.modal", () => {
        const textarea = document.getElementById("replyTextarea");
        const isDoneHidden = document.getElementById("replyDoneState")?.classList.contains("d-none") ?? true;
        if (textarea instanceof HTMLTextAreaElement && isDoneHidden) {
            textarea.focus();
            const end = textarea.value.length;
            textarea.setSelectionRange(end, end);
        }
    });

    document.getElementById("cancelReplyBtn")?.addEventListener("click", () => {
        pendingTransition = "backToReader";
        replyModal.hide();
    });

    document.getElementById("doneReplyReturnBtn")?.addEventListener("click", () => {
        pendingTransition = "reload";
        replyModal.hide();
    });

    replyEl.addEventListener("hidden.bs.modal", () => {
        if (pendingTransition === "backToReader" && activeMsg) {
            pendingTransition = null;
            readerModal.show();
        } else if (pendingTransition === "reload") {
            pendingTransition = null;
            window.location.reload();
        } else {
            cleanupStaleBackdropsIfNoModalOpen();
        }
    });

    const replyForm = document.getElementById("replyMessageForm");

    replyForm?.addEventListener("submit", async (e) => {
        e.preventDefault();
        if (!activeMsg) return;

        const textarea = document.getElementById("replyTextarea");
        const sendBtn = document.getElementById("sendReplyBtn");
        const fb = document.getElementById("replyFeedback");
        const replyText = textarea instanceof HTMLTextAreaElement ? textarea.value.trim() : "";

        if (!replyText) {
            if (fb) {
                fb.textContent = "Please enter a reply before sending.";
                fb.classList.remove("d-none");
            }
            return;
        }

        if (sendBtn instanceof HTMLButtonElement) sendBtn.disabled = true;
        fb?.classList.add("d-none");

        try {
            const params = new URLSearchParams({
                Id: String(activeMsg.id ?? ""),
                ReplyBody: replyText,
                __RequestVerificationToken: antiForgeryToken
            });

            const res = await fetch(replyUrl, {
                method: "POST",
                headers: { "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8" },
                body: params.toString()
            });

            const data = await res.json().catch(() => ({}));
            if (!res.ok) {
                throw new Error(data.message || "Failed to send reply.");
            }

            activeMsg.isRead = true;
            document.getElementById("replyComposeFields")?.classList.add("d-none");
            document.getElementById("replyComposeFooter")?.classList.add("d-none");

            const doneSubtext = document.getElementById("replyDoneSubtext");
            if (doneSubtext) {
                doneSubtext.textContent = `Sent to ${activeMsg.email} and marked as read.`;
            }

            document.getElementById("replyDoneState")?.classList.remove("d-none");
            document.getElementById("replyDoneFooter")?.classList.remove("d-none");
        } catch (err) {
            if (sendBtn instanceof HTMLButtonElement) sendBtn.disabled = false;
            if (fb) {
                fb.textContent = err instanceof Error ? err.message : "Could not send reply.";
                fb.classList.remove("d-none");
            }
        }
    });
});