(() => {
    "use strict";
    function showMessage(container, message, isError) {
        container.replaceChildren();
        const paragraph = document.createElement("p");
        paragraph.className = isError ? "ai-assistant-error" : "ai-assistant-note";
        paragraph.textContent = message;
        container.appendChild(paragraph);
    }
    function addList(container, heading, items) {
        if (!Array.isArray(items) || items.length === 0) return;
        const section = document.createElement("div");
        section.className = "ai-assistant-result-section";
        const title = document.createElement("h3");
        title.textContent = heading;
        section.appendChild(title);
        const list = document.createElement("ul");
        items.forEach(item => {
            const entry = document.createElement("li");
            entry.textContent = item;
            list.appendChild(entry);
        });
        section.appendChild(list);
        container.appendChild(section);
    }
    function renderTroubleshooting(container, data) {
        container.replaceChildren();
        addList(container, "Possible causes to investigate", data.possibleCauses);
        addList(container, "Prioritized troubleshooting plan", data.recommendedSteps);
        addList(container, "How to verify the results", data.verificationChecks);
        addList(container, "Precautions before making changes", data.precautions);
        addList(container, "When to escalate", data.escalationGuidance);
        addList(container, "Information to collect", data.informationToProvide);
        if (!container.children.length)
            showMessage(container, "No usable recommendations were returned. Please continue with the normal support process.", true);
    }
    function renderDescription(container, data) {
        container.replaceChildren();
        const heading = document.createElement("h3");
        heading.textContent = "Suggested improved description";
        container.appendChild(heading);

        const preview = document.createElement("textarea");
        preview.className = "form-control mb-2";
        preview.rows = 6;
        preview.maxLength = 4000;
        preview.value = data.improvedDescription || "";
        preview.setAttribute("aria-label", "Review and edit the suggested ticket description");
        container.appendChild(preview);

        addList(container, "Details you may want to add", data.missingDetails);

        const apply = document.createElement("button");
        apply.type = "button";
        apply.className = "btn btn-sm btn-primary mt-2";
        apply.textContent = "Use this description";
        apply.addEventListener("click", () => {
            const description = document.querySelector('[name="Description"]');
            if (!description) return;
            description.value = preview.value;
            description.dispatchEvent(new Event("input", { bubbles: true }));
            description.dispatchEvent(new Event("change", { bubbles: true }));
            apply.disabled = true;
            apply.textContent = "Description updated — review before submitting";
        });
        container.appendChild(apply);
    }
    function renderClassification(container, data) {
        container.replaceChildren();
        const summary = document.createElement("p");
        summary.className = "ai-assistant-summary";
        summary.textContent = data.summary;
        container.appendChild(summary);
        const suggestion = document.createElement("p");
        suggestion.className = "ai-assistant-suggestion";
        suggestion.textContent = "Suggested category: " + data.categoryName + " · Suggested priority: " + data.priorityName;
        container.appendChild(suggestion);
        addList(container, "Relevant keywords", data.keywords);
        const apply = document.createElement("button");
        apply.type = "button";
        apply.className = "btn btn-sm btn-primary mt-2";
        apply.textContent = "Use these suggestions";
        apply.addEventListener("click", () => {
            const category = document.getElementById("CategoryId");
            const priority = document.getElementById("PriorityId");
            if (category) {
                category.value = String(data.categoryId);
                category.dispatchEvent(new Event("change", { bubbles: true }));
            }
            if (priority) {
                priority.value = String(data.priorityId);
                priority.dispatchEvent(new Event("change", { bubbles: true }));
            }
            apply.disabled = true;
            apply.textContent = "Suggestions applied — review before submitting";
        });
        container.appendChild(apply);
    }
    async function requestSuggestions(button) {
        const form = button.closest("form");
        const action = button.dataset.aiRequest;
        const endpoint = button.dataset.aiEndpoint;
        const container = document.querySelector('[data-ai-results="' + action + '"]');
        if (!form || !endpoint || !container) return;
        const title = form.querySelector('[name="Title"]');
        const description = form.querySelector('[name="Description"]');
        if (action !== "technician" &&
            (!title || title.value.trim().length < 5 ||
             !description || description.value.trim().length < 10)) {
            showMessage(container, "Enter a title (at least 5 characters) and problem description (at least 10 characters) first.", true);
            return;
        }
        const originalText = button.textContent.trim();
        button.disabled = true;
        button.textContent = "Generating suggestions...";
        showMessage(container, "Please wait while the AI assistant reviews the ticket.", false);
        try {
            const response = await fetch(endpoint, {
                method: "POST",
                body: new FormData(form),
                headers: { "X-Requested-With": "XMLHttpRequest" },
                credentials: "same-origin"
            });
            const result = await response.json().catch(() => null);
            if (!response.ok || !result || result.success !== true) {
                showMessage(container,
                    result && result.message ? result.message :
                    "AI assistance is temporarily unavailable. You can continue using the normal ticket workflow.", true);
                return;
            }
            if (action === "description") renderDescription(container, result);
            else if (action === "classification") renderClassification(container, result);
            else renderTroubleshooting(container, result);
        } catch {
            showMessage(container, "Could not contact the AI service. You can continue using the normal ticket workflow.", true);
        } finally {
            button.disabled = false;
            button.textContent = originalText;
        }
    }
    document.addEventListener("click", event => {
        const button = event.target.closest("[data-ai-request]");
        if (button) {
            event.preventDefault();
            requestSuggestions(button);
        }
    });
})();