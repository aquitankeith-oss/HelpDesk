(function () {
    "use strict";

    const storagePrefix = "helpdesk:form-draft:v1:";
    const userId = document.body && document.body.dataset.draftUser;
    if (!userId) return;

    const userPrefix = storagePrefix + encodeURIComponent(userId) + ":";
    const pendingPrefix = userPrefix + "pending:";

    function normalizePath(path) {
        return path.toLowerCase().replace(/\/+$/, "") || "/";
    }

    function getFormPath(form) {
        try {
            return new URL(form.action, window.location.href).pathname;
        } catch (error) {
            return null;
        }
    }

    function getStorageKey(form) {
        const formPath = getFormPath(form);
        const draftId = form.dataset.draftKey;
        if (!formPath || !draftId) return null;
        return userPrefix + encodeURIComponent(formPath + ":" + draftId);
    }

    function getPendingKey(storageKey) {
        return pendingPrefix + encodeURIComponent(storageKey);
    }

    function getFields(form) {
        return Array.from(form.querySelectorAll("input[name], select[name], textarea[name]"))
            .filter(function (field) {
                const type = (field.type || "").toLowerCase();
                return !field.disabled &&
                    !field.hasAttribute("data-draft-ignore") &&
                    type !== "hidden" && type !== "password" && type !== "file" &&
                    type !== "submit" && type !== "reset" && type !== "button" && type !== "image" &&
                    field.name !== "__RequestVerificationToken";
            });
    }

    function getFieldType(field) {
        return field instanceof HTMLSelectElement ? "select" :
            field instanceof HTMLTextAreaElement ? "textarea" :
                (field.type || "text").toLowerCase();
    }

    function readDraft(storageKey) {
        try {
            const draft = JSON.parse(localStorage.getItem(storageKey) || "null");
            return draft && draft.version === 1 && Array.isArray(draft.fields) ? draft : null;
        } catch (error) {
            return null;
        }
    }

    function saveDraft(form, storageKey) {
        if (form.dataset.draftCleared === "true") return;
        const indexes = Object.create(null);
        const fields = getFields(form).map(function (field) {
            const type = getFieldType(field);
            const groupKey = field.name + "\u0000" + type;
            const index = indexes[groupKey] || 0;
            indexes[groupKey] = index + 1;
            const savedField = { name: field.name, type: type, index: index };

            if (type === "checkbox" || type === "radio") {
                savedField.checked = field.checked;
            } else if (type === "select" && field.multiple) {
                savedField.value = Array.from(field.selectedOptions).map(function (option) { return option.value; });
            } else {
                savedField.value = field.value;
            }
            return savedField;
        });

        const container = document.querySelector(".hd-main-wrapper");
        const draft = {
            version: 1,
            fields: fields,
            scroll: { x: window.scrollX, y: window.scrollY, cy: container ? container.scrollTop : 0 }
        };
        try {
            localStorage.setItem(storageKey, JSON.stringify(draft));
        } catch (error) {
            // Draft persistence is an enhancement only.
        }
    }

    function saveDraftPosition(storageKey, draft) {
        const container = document.querySelector(".hd-main-wrapper");
        draft.scroll = { x: window.scrollX, y: window.scrollY, cy: container ? container.scrollTop : 0 };
        try {
            localStorage.setItem(storageKey, JSON.stringify(draft));
        } catch (error) {
            // Draft persistence is an enhancement only.
        }
    }

    function restoreDraft(form, draft) {
        const indexes = Object.create(null);
        const changedFields = [];
        getFields(form).forEach(function (field) {
            const type = getFieldType(field);
            const groupKey = field.name + "\u0000" + type;
            const index = indexes[groupKey] || 0;
            indexes[groupKey] = index + 1;
            const savedField = draft.fields.find(function (item) {
                return item.name === field.name && item.type === type && item.index === index;
            });
            if (!savedField) return;

            if (type === "checkbox" || type === "radio") {
                field.checked = savedField.checked === true;
            } else if (type === "select" && field.multiple) {
                const values = Array.isArray(savedField.value) ? savedField.value : [];
                Array.from(field.options).forEach(function (option) {
                    option.selected = values.includes(option.value);
                });
            } else if (typeof savedField.value === "string") {
                field.value = savedField.value;
            }
            changedFields.push(field);
        });

        changedFields.filter(function (field) {
            return field instanceof HTMLSelectElement || field.type === "checkbox" || field.type === "radio";
        }).forEach(function (field) {
            field.dispatchEvent(new Event("change", { bubbles: true }));
        });
    }

    function clearDraft(form, storageKey) {
        form.dataset.draftCleared = "true";
        try {
            localStorage.removeItem(storageKey);
            localStorage.removeItem(getPendingKey(storageKey));
        } catch (error) {
            // Draft persistence is an enhancement only.
        }
    }

    function showDraftBox(form, draft, onResume, onDiscard) {
        const box = document.createElement("div");
        box.className = "alert alert-info d-flex flex-wrap align-items-center justify-content-between gap-3";
        box.setAttribute("role", "status");

        const message = document.createElement("span");
        message.textContent = "An unfinished draft is available. Resume it or discard it.";

        const actions = document.createElement("div");
        actions.className = "d-flex gap-2 ms-auto";

        const resumeButton = document.createElement("button");
        resumeButton.type = "button";
        resumeButton.className = "btn btn-sm btn-primary";
        resumeButton.textContent = "Resume draft";
        resumeButton.addEventListener("click", function () {
            onResume();
            box.remove();
            window.requestAnimationFrame(function () {
                window.requestAnimationFrame(function () {
                    if (draft.scroll && Number.isFinite(draft.scroll.x) && Number.isFinite(draft.scroll.y)) {
                        window.scrollTo({ left: draft.scroll.x, top: draft.scroll.y, behavior: "instant" });
                    }
                    const container = document.querySelector(".hd-main-wrapper");
                    if (container && draft.scroll && Number.isFinite(draft.scroll.cy)) {
                        container.scrollTo({ top: draft.scroll.cy, behavior: "instant" });
                    }
                });
            });
        });

        const discardButton = document.createElement("button");
        discardButton.type = "button";
        discardButton.className = "btn btn-sm btn-outline-secondary";
        discardButton.textContent = "Discard draft";
        discardButton.addEventListener("click", function () {
            onDiscard();
            box.remove();
        });

        actions.append(resumeButton, discardButton);
        box.append(message, actions);
        form.insertAdjacentElement("beforebegin", box);
        return box;
    }

    function clearSubmittedDrafts() {
        const currentPath = normalizePath(window.location.pathname);
        const pendingKeys = [];
        try {
            for (let index = 0; index < localStorage.length; index++) {
                const key = localStorage.key(index);
                if (key && key.startsWith(pendingPrefix)) pendingKeys.push(key);
            }

            pendingKeys.forEach(function (pendingKey) {
                let submission;
                try {
                    submission = JSON.parse(localStorage.getItem(pendingKey) || "null");
                } catch (error) {
                    localStorage.removeItem(pendingKey);
                    return;
                }
                if (submission && submission.storageKey && submission.formPath &&
                    normalizePath(submission.formPath) !== currentPath) {
                    localStorage.removeItem(submission.storageKey);
                }
                localStorage.removeItem(pendingKey);
            });
        } catch (error) {
            // Draft persistence is an enhancement only.
        }
    }

    clearSubmittedDrafts();

    document.querySelectorAll("form[data-draft-key]").forEach(function (form) {
        const storageKey = getStorageKey(form);
        if (!storageKey) return;

        let hasProgress = false;
        let draftBox = null;
        let savedDraft = readDraft(storageKey);
        if (savedDraft) {
            draftBox = showDraftBox(form, savedDraft, function () {
                form.dataset.draftRestoring = "true";
                restoreDraft(form, savedDraft);
                delete form.dataset.draftRestoring;
                hasProgress = true;
                draftBox = null;
                saveDraft(form, storageKey);
            }, function () {
                clearDraft(form, storageKey);
                hasProgress = false;
                savedDraft = null;
                draftBox = null;
            });
        }

        function captureProgress() {
            if (form.dataset.draftRestoring === "true") return;
            hasProgress = true;
            if (draftBox) {
                draftBox.remove();
                draftBox = null;
                savedDraft = null;
            }
            saveDraft(form, storageKey);
        }

        form.addEventListener("input", captureProgress);
        form.addEventListener("change", captureProgress);
        form.addEventListener("reset", function () {
            window.setTimeout(captureProgress, 0);
        });

        let scrollFrame = 0;
        window.addEventListener("scroll", function () {
            if (scrollFrame) return;
            scrollFrame = window.requestAnimationFrame(function () {
                scrollFrame = 0;
                if (hasProgress) saveDraft(form, storageKey);
                else if (savedDraft) saveDraftPosition(storageKey, savedDraft);
            });
        }, { passive: true });

        document.addEventListener("visibilitychange", function () {
            if (document.visibilityState !== "hidden") return;
            if (hasProgress) saveDraft(form, storageKey);
            else if (savedDraft) saveDraftPosition(storageKey, savedDraft);
        });
        window.addEventListener("pagehide", function () {
            if (hasProgress) saveDraft(form, storageKey);
            else if (savedDraft) saveDraftPosition(storageKey, savedDraft);
        });

        document.addEventListener("submit", function (event) {
            if (event.target !== form) return;
            if (hasProgress) saveDraft(form, storageKey);
            if (event.defaultPrevented) return;

            try {
                localStorage.setItem(getPendingKey(storageKey), JSON.stringify({
                    storageKey: storageKey,
                    formPath: getFormPath(form)
                }));
            } catch (error) {
                // Draft persistence is an enhancement only.
            }
        });
    });

    document.addEventListener("click", function (event) {
        const target = event.target instanceof Element ? event.target.closest("[data-draft-clear]") : null;
        const form = target && target.closest("form[data-draft-key]");
        if (form) clearDraft(form, getStorageKey(form));
    });
})();
