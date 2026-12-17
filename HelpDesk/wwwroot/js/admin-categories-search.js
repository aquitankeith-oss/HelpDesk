// AJAX search and filters for AdminCategories, following the Ticket Queue interaction pattern.
(() => {
    const form = document.getElementById('category-filter-form');
    const results = document.getElementById('category-results');
    const feedback = document.getElementById('category-search-feedback');
    if (!(form instanceof HTMLFormElement) || !results || !window.fetch || !window.AbortController) return;

    let timer = 0;
    let active = null;
    let pending = '';

    function urlFor(page = 1) {
        const url = new URL(form.action, window.location.href);
        new FormData(form).forEach((value, key) => {
            if (typeof value === 'string' && value !== '') url.searchParams.set(key, value);
        });
        url.searchParams.set('page', String(page));
        return url.href;
    }

    function cancel() {
        window.clearTimeout(timer);
        if (active) active.abort();
        active = null;
        pending = '';
    }

    async function load(url) {
        if (active && pending === url) return;
        cancel();
        const request = new AbortController();
        active = request;
        pending = url;
        results.setAttribute('aria-busy', 'true');
        results.classList.add('opacity-50');
        if (feedback) {
            feedback.className = 'small mb-2 text-muted';
            feedback.textContent = 'Searching…';
        }

        try {
            const response = await fetch(url, {
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                signal: request.signal,
                credentials: 'same-origin',
                cache: 'no-store'
            });
            if (response.redirected || response.status === 401 || response.status === 403)
                throw new Error('Your session has expired or access is denied. Reload the page to continue.');
            if (!response.ok || response.headers.get('X-Category-Fragment') !== '1')
                throw new Error('Could not load categories. Check your connection and try again. Previous results remain visible.');

            const html = await response.text();
            if (active !== request || request.signal.aborted) return;
            results.innerHTML = html;
            window.history.replaceState(null, '', url);
            if (feedback) feedback.textContent = 'Results updated.';
        } catch (error) {
            if (active !== request || request.signal.aborted) return;
            if (feedback) {
                feedback.className = 'small mb-2 text-danger';
                const message = error instanceof Error && error.message.startsWith('Your session has expired')
                    ? error.message
                    : 'Could not load categories. Check your connection and try again.';
                feedback.textContent = message + ' Previous results remain visible.';
            }
        } finally {
            if (active === request) {
                active = null;
                pending = '';
                results.classList.remove('opacity-50');
                results.setAttribute('aria-busy', 'false');
            }
        }
    }

    const search = form.querySelector('[name="Search"]');
    search?.addEventListener('input', () => {
        cancel();
        if (feedback) feedback.textContent = 'Searching…';
        timer = window.setTimeout(() => load(urlFor()), 350);
    });

    form.querySelectorAll('select').forEach(select => select.addEventListener('change', () => {
        const page = select.name === 'SortBy' || select.name === 'SortDirection'
            ? Number(new URL(window.location.href).searchParams.get('page')) || 1
            : 1;
        load(urlFor(page));
    }));
    results.addEventListener('click', event => {
        const button = event.target instanceof Element ? event.target.closest('button[data-page]') : null;
        if (!button || button.disabled || results.getAttribute('aria-busy') === 'true') return;
        const page = Number(button.dataset.page);
        if (Number.isInteger(page) && page > 0) load(urlFor(page));
    });
    form.addEventListener('submit', event => {
        event.preventDefault();
        load(urlFor());
    });

    document.getElementById('clear-category-filters')?.addEventListener('click', () => {
        const searchInput = form.querySelector('[name="Search"]');
        if (searchInput) searchInput.value = '';
        form.querySelectorAll('select').forEach(select => { select.selectedIndex = 0; });
        load(urlFor());
    });
})();