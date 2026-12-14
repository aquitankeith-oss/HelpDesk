/* Makes submitted and assigned ticket rows on the admin user details page open the staff ticket view. */
(() => {
    const rowSelector = 'tr.admin-user-ticket-row[data-href]';

    document.addEventListener('click', event => {
        if (!(event.target instanceof Element) || event.defaultPrevented || event.button !== 0 ||
            event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        if (event.target.closest('a, button, input, select, textarea') || window.getSelection()?.toString()) return;

        const row = event.target.closest(rowSelector);
        if (row?.dataset.href) window.location.assign(row.dataset.href);
    });

    document.addEventListener('keydown', event => {
        if (event.key !== 'Enter' && event.key !== ' ') return;
        if (!(event.target instanceof Element)) return;

        const row = event.target.closest(rowSelector);
        if (!row || event.target !== row || !row.dataset.href) return;

        event.preventDefault();
        window.location.assign(row.dataset.href);
    });
})();
