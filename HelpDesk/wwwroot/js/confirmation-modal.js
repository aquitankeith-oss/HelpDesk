(() => {
    "use strict";

    const modalElement = document.getElementById("appConfirmationModal");
    if (!modalElement || !window.bootstrap?.Modal) return;

    const titleElement = document.getElementById("appConfirmationTitle");
    const messageElement = document.getElementById("appConfirmationMessage");
    const iconElement = document.getElementById("appConfirmationIcon");
    const confirmButton = document.getElementById("appConfirmationAccept");
    const modal = bootstrap.Modal.getOrCreateInstance(modalElement);
    const confirmedForms = new WeakSet();
    let pendingAction = null;
    let activeTrigger = null;

    function openConfirmation(options, action) {
        if (pendingAction) return;

        pendingAction = action;
        activeTrigger = document.activeElement;
        titleElement.textContent = options.title || "Are you sure?";
        messageElement.textContent = options.message || "Please confirm that you want to continue.";
        confirmButton.textContent = options.button || "Continue";

        const style = options.style || "danger";
        confirmButton.className = "btn " + (style === "primary" ? "btn-primary" : style === "warning" ? "btn-warning" : "btn-danger");
        iconElement.className = "confirmation-modal-icon " + (style === "primary" || style === "warning" ? style : "");
        iconElement.innerHTML = style === "primary"
            ? '<i class="bi bi-check-circle" aria-hidden="true"></i>'
            : style === "warning"
                ? '<i class="bi bi-exclamation-triangle" aria-hidden="true"></i>'
                : '<i class="bi bi-shield-exclamation" aria-hidden="true"></i>';

        modal.show();
    }

    document.addEventListener("submit", function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.hasAttribute("data-confirm")) return;

        if (confirmedForms.has(form)) {
            confirmedForms.delete(form);
            return;
        }

        event.preventDefault();
        const submitter = event.submitter;
        const options = {
            title: form.dataset.confirmTitle,
            message: form.dataset.confirm,
            button: form.dataset.confirmButton || submitter?.dataset.confirmButton || "Confirm",
            style: form.dataset.confirmStyle || "danger"
        };

        openConfirmation(options, function () {
            confirmedForms.add(form);
            if (typeof form.requestSubmit === "function") {
                if (submitter && submitter.form === form) form.requestSubmit(submitter);
                else form.requestSubmit();
            } else {
                confirmedForms.delete(form);
                form.submit();
            }
        });
    });

    document.addEventListener("click", function (event) {
        const link = event.target.closest("a[data-confirm-link]");
        if (!link) return;

        event.preventDefault();
        openConfirmation({
            title: link.dataset.confirmTitle,
            message: link.dataset.confirmLink,
            button: link.dataset.confirmButton || "Continue",
            style: link.dataset.confirmStyle || "warning"
        }, function () {
            window.location.assign(link.href);
        });
    });

    confirmButton.addEventListener("click", function () {
        if (!pendingAction) return;
        const action = pendingAction;
        pendingAction = null;
        modal.hide();
        action();
    });

    modalElement.addEventListener("hidden.bs.modal", function () {
        pendingAction = null;
        if (activeTrigger instanceof HTMLElement && activeTrigger.isConnected) activeTrigger.focus();
        activeTrigger = null;
    });
})();
