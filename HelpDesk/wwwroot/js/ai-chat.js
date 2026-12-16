(() => {
    "use strict";

    const form = document.getElementById("ai-chat-form");
    const input = document.getElementById("ai-chat-input");
    const sendButton = document.getElementById("ai-chat-send");
    const messagesElement = document.getElementById("ai-chat-messages");
    const newChatButton = document.getElementById("ai-chat-new");
    if (!form || !input || !sendButton || !messagesElement) return;

    const history = [];
    const endpoint = form.action;

    function addMessage(role, content, pending = false) {
        const wrapper = document.createElement("div");
        wrapper.className = "ai-chat-message " + role + (pending ? " pending" : "");
        const bubble = document.createElement("div");
        bubble.className = "ai-chat-bubble";
        bubble.textContent = content;
        wrapper.appendChild(bubble);
        messagesElement.appendChild(wrapper);
        messagesElement.scrollTop = messagesElement.scrollHeight;
        return wrapper;
    }

    function resetChat() {
        history.length = 0;
        messagesElement.replaceChildren();
        addMessage("assistant", "Hello! I'm your IT support assistant. Tell me what issue you're experiencing, and I'll help you troubleshoot it one step at a time.");
        input.value = "";
        input.focus();
    }

    newChatButton?.addEventListener("click", resetChat);

    input.addEventListener("keydown", event => {
        if (event.key === "Enter" && !event.shiftKey) {
            event.preventDefault();
            form.requestSubmit();
        }
    });

    form.addEventListener("submit", async event => {
        event.preventDefault();
        const message = input.value.trim();
        if (!message || sendButton.disabled) return;

        const userBubble = addMessage("user", message);
        const pending = addMessage("assistant", "Thinking...", true);
        const priorHistory = history.slice(-8);
        history.push({ role: "user", content: message });
        input.value = "";
        input.disabled = true;
        sendButton.disabled = true;
        if (newChatButton) newChatButton.disabled = true;

        try {
            const data = new FormData(form);
            data.set("Message", message);
            data.set("HistoryJson", JSON.stringify(priorHistory));

            const response = await fetch(endpoint, {
                method: "POST",
                body: data,
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });
            const result = await response.json().catch(() => null);
            pending.remove();

            if (!response.ok || !result || result.success !== true || typeof result.message !== "string") {
                history.pop();
                userBubble.remove();
                addMessage("assistant", result?.message || "I couldn't get a response right now. Please try again.");
                input.value = message;
                return;
            }

            history.push({ role: "assistant", content: result.message });
            while (history.length > 8) history.shift();
            addMessage("assistant", result.message);
        } catch {
            pending.remove();
            history.pop();
            userBubble.remove();
            addMessage("assistant", "I couldn't connect to the AI service. Please check your connection and try again.");
            input.value = message;
        } finally {
            input.disabled = false;
            sendButton.disabled = false;
            if (newChatButton) newChatButton.disabled = false;
            input.focus();
        }
    });
})();
