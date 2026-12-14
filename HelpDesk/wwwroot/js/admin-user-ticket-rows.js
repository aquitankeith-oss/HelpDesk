/* Makes whole ticket rows on the admin user details page open the ticket. Links inside rows keep working. */
(() => {
    document.addEventListener('click', event => {
        if (!(event.target instanceof Element) || event.defaultPrevented || event.button !== 0 ||
            event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        if (event.target.closest('a, button, input, select, textarea') || window.getSelection()?.toString()) return;
        const row = event.target.closest('tr.admin-user-ticket-row[data-href]');
        if (row) window.location.assign(row.dataset.href);
    });
})();
