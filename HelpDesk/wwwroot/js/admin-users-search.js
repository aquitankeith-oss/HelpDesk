// Live search for User management: results update while typing, without pressing Enter.
(() => {
    const form = document.getElementById('user-filter-form');
    const results = document.getElementById('user-results');
    const feedback = document.getElementById('user-search-feedback');
    const clear = document.getElementById('clear-user-filters');
    if (!(form instanceof HTMLFormElement) || !results || !feedback || !window.fetch || !window.AbortController) return;

    let timer = 0;
    let active = null;

    function cancel() {
        window.clearTimeout(timer);
        active?.abort();
        active = null;
    }

    async function load() {
        cancel();
        const request = new AbortController();
        active = request;

        const url = new URL(form.action, window.location.href);
        new FormData(form).forEach((value, key) => {
            if (typeof value === 'string' && value.trim() !== '') url.searchParams.set(key, value);
        });

        results.setAttribute('aria-busy', 'true');
        results.classList.add('opacity-50');
        feedback.className = 'small mt-2 text-muted';
        feedback.textContent = 'Loading users…';
        try {
            const response = await fetch(url, { signal: request.signal, credentials: 'same-origin', cache: 'no-store' });
            if (response.redirected || !response.ok) throw new Error('Could not load users. Check your connection and try again. Previous results remain visible.');

            const page = new DOMParser().parseFromString(await response.text(), 'text/html');
            const next = page.getElementById('user-results');
            if (!next) throw new Error('Could not load users. Check your connection and try again. Previous results remain visible.');
            if (active !== request) return;

            results.innerHTML = next.innerHTML;
            window.localizeTimes?.(results);
            window.history.replaceState(null, '', url);
            if (pageInput) pageInput.value = url.searchParams.get('Page') || '1';
            if (clear) clear.hidden = !url.searchParams.has('Search') && !url.searchParams.has('Role') && !url.searchParams.has('Status');
            feedback.className = 'visually-hidden';
            feedback.textContent = 'Results updated.';
        } catch {
            if (active !== request) return;
            feedback.className = 'small mt-2 text-danger';
            feedback.textContent = 'Could not load users. Check your connection and try again. Previous results remain visible.';
        } finally {
            if (active === request) {
                active = null;
                results.classList.remove('opacity-50');
                results.setAttribute('aria-busy', 'false');
            }
        }
    }

    const pageInput = form.querySelector('[name="Page"]');
    form.querySelector('[name="Search"]')?.addEventListener('input', () => {
        if (pageInput) pageInput.value = '1';
        cancel();
        results.setAttribute('aria-busy', 'true');
        feedback.className = 'small mt-2 text-muted';
        feedback.textContent = 'Loading users…';
        timer = window.setTimeout(load, 350);
    });
    form.querySelectorAll('select').forEach(select => select.addEventListener('change', () => {
        if (select.name !== 'SortBy' && select.name !== 'SortDirection' && pageInput) pageInput.value = '1';
        load();
    }));
    form.addEventListener('submit', event => { event.preventDefault(); load(); });
})();


// The whole row opens the user. The name stays a real link for keyboard users.
document.addEventListener('click', event => {
    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    const row = event.target instanceof Element ? event.target.closest('[data-user-row]') : null;
    if (!row || event.target.closest('a,button,input,select,textarea') || window.getSelection()?.toString()) return;
    const link = row.querySelector('.admin-user-name');
    if (link) window.location.assign(link.href);
});
