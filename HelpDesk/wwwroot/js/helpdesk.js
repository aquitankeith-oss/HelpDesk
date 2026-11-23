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