// Converts <time data-utc="..."> elements from UTC to the visitor's local time.
window.localizeTimes = function (root) {
    (root || document).querySelectorAll('time[data-utc]').forEach(function (el) {
        var date = new Date(el.getAttribute('data-utc'));
        if (isNaN(date.getTime())) {
            return;
        }
        el.textContent = date.toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' });
        el.title = 'Shown in your local time';
    });
};

document.addEventListener('DOMContentLoaded', function () {
    window.localizeTimes(document);
});


// Show / hide password buttons: <button data-toggle-password="#Password">
document.addEventListener('click', function (event) {
    var button = event.target.closest('[data-toggle-password]');
    if (!button) {
        return;
    }
    var input = document.querySelector(button.getAttribute('data-toggle-password'));
    if (!input) {
        return;
    }
    var show = input.type === 'password';
    var label = button.getAttribute('data-toggle-label') || 'password';
    input.type = show ? 'text' : 'password';
    button.textContent = show ? 'Hide' : 'Show';
    button.setAttribute('aria-label', (show ? 'Hide ' : 'Show ') + label);
});

// A click anywhere on a [data-row-link] row opens its [data-row-target] link.
document.addEventListener('click', function (event) {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    const row = event.target instanceof Element ? event.target.closest('[data-row-link]') : null;
    if (!row || event.target.closest('a,button,input,select,textarea,form') || window.getSelection()?.toString()) return;
    const link = row.querySelector('[data-row-target]');
    if (link) window.location.assign(link.href);
});

// Automatically dismiss status alerts while allowing time to read them.
document.addEventListener('DOMContentLoaded', function () {
    if (!window.bootstrap) {
        return;
    }

    document.querySelectorAll('[data-auto-dismiss]').forEach(function (el) {
        var delay = Number(el.getAttribute('data-auto-dismiss'));
        var timerId = null;
        var hovered = false;
        var focused = el.contains(document.activeElement);

        function clearTimer() {
            if (timerId !== null) {
                window.clearTimeout(timerId);
                timerId = null;
            }
        }

        function startTimer() {
            if (!el.isConnected || hovered || focused || timerId !== null) {
                return;
            }
            timerId = window.setTimeout(function () {
                timerId = null;
                if (el.isConnected && !hovered && !focused) {
                    window.bootstrap.Alert.getOrCreateInstance(el).close();
                }
            }, delay);
        }

        el.addEventListener('mouseenter', function () {
            hovered = true;
            clearTimer();
        });
        el.addEventListener('mouseleave', function () {
            hovered = false;
            startTimer();
        });
        el.addEventListener('focusin', function () {
            focused = true;
            clearTimer();
        });
        el.addEventListener('focusout', function (event) {
            focused = event.relatedTarget instanceof Node && el.contains(event.relatedTarget);
            startTimer();
        });

        startTimer();
    });
});