// Shared progressive enhancement for personal tickets and staff queue.
(function () {
    const form = document.getElementById('ticket-filter-form');
    const list = document.getElementById('ticket-list');
    const feedback = document.getElementById('ticket-feedback');
    if (!(form instanceof HTMLFormElement) || !list || !feedback || !window.fetch || !window.AbortController) return;
    let timer = 0;
    /** @type {AbortController|null} */
    let active = null;
    let pending = '';
    const clear = document.getElementById('clear-filters');
    if (clear) clear.hidden = false;
    function urlFor(page = 1) {
        const url = new URL(form.action, location.href);
        new FormData(form).forEach((value, key) => { if (typeof value === 'string' && value !== '') url.searchParams.set(key, value); });
        url.searchParams.set('Page', String(page));
        return url.href;
    }
    function cancel() {
        window.clearTimeout(timer);
        if (active) active.abort();
        active = null; pending = '';
    }
    async function load(url) {
        if (active && pending === url) return;
        cancel();
        const request = new AbortController();
        active = request; pending = url;
        list.setAttribute('aria-busy', 'true');
        list.classList.add('opacity-50');
        feedback.className = 'small mb-2 text-muted';
        feedback.textContent = 'Loading tickets…';
        try {
            const response = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, signal: request.signal, credentials: 'same-origin', cache: 'no-store' });
            if (response.redirected || response.status === 401 || response.status === 403) throw new Error('Your session has expired or access is denied. Reload the page to continue.');
            if (response.status === 400) throw new Error('Invalid filters. Please check your selections.');
            if (!response.ok || response.headers.get('X-Ticket-Fragment') !== '1') throw new Error('Could not load tickets. Please try again.');
            const html = await response.text();
            if (active !== request || request.signal.aborted) return;
            list.innerHTML = html;
            if (typeof window.localizeTimes === 'function') window.localizeTimes(list);
            history.replaceState(null, '', url);
            feedback.textContent = 'Results updated.';
        } catch (error) {
            if (active !== request || request.signal.aborted) return;
            feedback.className = 'small mb-2 text-danger';
            const message = error instanceof Error && (error.message.startsWith('Your session has expired') || error.message.startsWith('Invalid filters.'))
                ? error.message
                : 'Could not load tickets. Check your connection and try again.';
            feedback.textContent = message + ' Previous results remain visible.';
        } finally {
            if (active === request) {
                active = null; pending = '';
                list.classList.remove('opacity-50');
                list.setAttribute('aria-busy', 'false');
            }
        }
    }
    form.querySelector('#Search')?.addEventListener('input', () => {
        cancel();
        list.setAttribute('aria-busy', 'true');
        feedback.textContent = 'Searching…';
        timer = window.setTimeout(() => load(urlFor()), 350);
    });
    form.querySelectorAll('select').forEach(el => el.addEventListener('change', () => load(urlFor())));
    form.addEventListener('submit', event => { event.preventDefault(); load(urlFor()); });
    clear?.addEventListener('click', () => {
        form.querySelectorAll('input[type="search"]').forEach(el => { if (el instanceof HTMLInputElement) el.value = ''; });
        form.querySelectorAll('select').forEach(el => { if (el instanceof HTMLSelectElement) el.selectedIndex = 0; });
        load(urlFor());
    });
    list.addEventListener('click', event => {
        if (!(event.target instanceof Element) || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        const link = event.target.closest('a[data-page]');
        if (!(link instanceof HTMLAnchorElement)) return;
        event.preventDefault();
        if (link.closest('.disabled, .active, .is-disabled') || link.getAttribute('aria-current') === 'page' || active || list.getAttribute('aria-busy') === 'true') return;
        const page = Number(link.dataset.page);
        if (Number.isInteger(page) && page > 0) load(urlFor(page));
    });
})();

// Preserve native links and support pointer activation of the rest of a ticket row.
document.addEventListener('click', function (event) {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    const row = event.target.closest('[data-ticket-row]');
    if (!row || event.target.closest('a,button,input,select,textarea') || window.getSelection()?.toString()) return;
    const link = row.querySelector('.hd-ticket-link');
    if (link) window.location.assign(link.href);
});
