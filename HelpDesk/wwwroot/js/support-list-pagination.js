/* Progressive enhancement: existing server-rendered records and forms remain intact. */
(() => {
    document.querySelectorAll('[data-sr-list]').forEach(root => {
        const table = root.querySelector('.hd-table');
        if (!table) return;
        const rows = Array.from(table.tBodies[0].rows);
        const input = root.querySelector('[data-sr-search]');
        const statusFilter = root.querySelector('[data-sr-filter-status]');
        const ticketFilter = root.querySelector('[data-sr-filter-tickets]');
        const clearFilters = root.querySelector('[data-sr-filter-clear]');
        const tools = root.querySelector('[data-sr-tools]');
        const footer = root.querySelector('[data-sr-pagination]');
        const count = root.querySelector('[data-sr-count]');
        const nav = root.querySelector('[data-sr-nav]');
        const empty = root.querySelector('[data-sr-empty]');
        const size = 10;
        let page = 1;
        function render(focusLabel) {
            const term = input?.value.trim().toLowerCase() || '';
            const status = statusFilter?.value || 'all';
            const tickets = ticketFilter?.value || 'all';
            const filtered = rows.filter(row => {
                const matchesSearch = Array.from(row.cells).slice(0, -1).some(cell => cell.textContent.toLowerCase().includes(term));
                const rowStatus = row.cells[3]?.textContent.trim().toLowerCase() || '';
                const ticketCount = Number(row.cells[2]?.textContent.trim() || 0);
                const matchesStatus = status === 'all' || rowStatus.includes(status);
                const matchesTickets = tickets === 'all' || (tickets === 'with' ? ticketCount > 0 : ticketCount === 0);
                return matchesSearch && matchesStatus && matchesTickets;
            });
            const pages = Math.max(1, Math.ceil(filtered.length / size));
            page = Math.max(1, Math.min(page, pages));
            const start = (page - 1) * size;
            const shown = new Set(filtered.slice(start, start + size));
            rows.forEach(row => { row.hidden = !shown.has(row); });
            if (empty) empty.hidden = filtered.length !== 0;
            if (footer) footer.hidden = false;
            if (nav) nav.hidden = pages <= 1;
            if (count) count.innerHTML = `Page <strong>${page}</strong> of <strong>${pages}</strong>`;
            if (!nav) return;
            nav.replaceChildren();
            function add(label, target, disabled, current, icon) {
                const button = document.createElement('button');
                button.type = 'button'; button.className = 'hd-list-page-btn'; button.disabled = disabled;
                if (icon) {
                    const glyph = document.createElement('i');
                    glyph.className = `bi bi-chevron-${icon}`; glyph.setAttribute('aria-hidden', 'true');
                    button.append(glyph);
                    button.setAttribute('aria-label', label);
                } else {
                    button.textContent = label;
                    button.setAttribute('aria-label', `Page ${label}`);
                }
                if (current) button.setAttribute('aria-current', 'page');
                button.addEventListener('click', () => { page = target; render(label); });
                nav.append(button);
            }
            function gap() {
                const span = document.createElement('span');
                span.className = 'hd-list-page-gap'; span.setAttribute('aria-hidden', 'true'); span.textContent = '…';
                nav.append(span);
            }
            // Same window as the server-rendered lists: 5 consecutive pages plus first/last with ellipses.
            const windowSize = 5;
            let first = Math.max(1, page - Math.floor(windowSize / 2));
            const last = Math.min(pages, first + windowSize - 1);
            first = Math.max(1, last - windowSize + 1);
            add('Previous page', page - 1, page === 1, false, 'left');
            if (first > 1) { add('1', 1, false, false); if (first > 2) gap(); }
            for (let p = first; p <= last; p++) add(String(p), p, false, p === page);
            if (last < pages) { if (last < pages - 1) gap(); add(String(pages), pages, false, false); }
            add('Next page', page + 1, page === pages, false, 'right');
            if (focusLabel) {
                const buttons = Array.from(nav.querySelectorAll('button'));
                (buttons.find(b => (b.textContent === focusLabel || b.getAttribute('aria-label') === focusLabel) && !b.disabled) || buttons.find(b => b.getAttribute('aria-current') === 'page'))?.focus();
            }
        }
        root.querySelector('[data-sr-form]')?.addEventListener('submit', event => { event.preventDefault(); page = 1; render(); });
        input?.addEventListener('input', () => { page = 1; render(); });
        statusFilter?.addEventListener('change', () => { page = 1; render(); });
        ticketFilter?.addEventListener('change', () => { page = 1; render(); });
        clearFilters?.addEventListener('click', () => {
            if (input) input.value = '';
            if (statusFilter) statusFilter.value = 'all';
            if (ticketFilter) ticketFilter.value = 'all';
            page = 1;
            render();
        });
        if (tools) tools.hidden = false;
        render();
    });
})();
