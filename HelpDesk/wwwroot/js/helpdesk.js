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

// Loading feedback: forms marked data-loading disable their submit button and show a spinner
// once the browser has accepted the form (nothing happens if validation fails).
document.addEventListener('submit', function (event) {
    var form = event.target;
    if (!form.matches || !form.matches('form[data-loading]')) {
        return;
    }
    setTimeout(function () {
        if (event.defaultPrevented) {
            return; // validation stopped the submit
        }
        var button = form.querySelector('button[type="submit"]');
        if (!button || button.disabled) {
            return;
        }
        button.setAttribute('data-original-html', button.innerHTML);
        button.disabled = true;
        button.innerHTML = '<span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>' +
            (button.getAttribute('data-loading-text') || 'Please wait...');
    }, 0);
});

// If the user presses Back, the browser may restore the page with the button still disabled.
window.addEventListener('pageshow', function (event) {
    if (!event.persisted) {
        return;
    }
    document.querySelectorAll('button[data-original-html]').forEach(function (button) {
        button.innerHTML = button.getAttribute('data-original-html');
        button.removeAttribute('data-original-html');
        button.disabled = false;
    });
});

// A click anywhere on a [data-row-link] row opens its [data-row-target] link.
document.addEventListener('click', function (event) {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    const row = event.target instanceof Element ? event.target.closest('[data-row-link]') : null;
    if (!row || event.target.closest('a,button,input,select,textarea,form') || window.getSelection()?.toString()) return;
    const link = row.querySelector('[data-row-target]');
    if (link) window.location.assign(link.href);
});