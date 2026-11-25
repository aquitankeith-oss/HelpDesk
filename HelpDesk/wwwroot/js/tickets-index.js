// AJAX search and filtering for "My tickets": updates the list without reloading the page.
(function () {
    var form = document.getElementById('ticket-filter-form');
    var container = document.getElementById('ticket-list');
    if (!form || !container) {
        return;
    }

    var debounceTimer = null;
    var currentRequest = null;

    function buildUrl(page) {
        var params = new URLSearchParams(new FormData(form));
        Array.from(params.entries()).forEach(function (entry) {
            if (entry[1] === '') {
                params.delete(entry[0]);
            }
        });
        if (page > 1) {
            params.set('page', page);
        }
        var query = params.toString();
        return form.getAttribute('action') + (query ? '?' + query : '');
    }

    async function load(url) {
        if (currentRequest) {
            currentRequest.abort(); // ignore stale responses while the user keeps typing
        }
        var thisRequest = new AbortController();
        currentRequest = thisRequest;
        container.classList.add('opacity-50');

        try {
            var response = await fetch(url, {
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                signal: thisRequest.signal
            });
            if (!response.ok) {
                throw new Error('Request failed');
            }
            container.innerHTML = await response.text();
            window.localizeTimes(container);
            history.replaceState(null, '', url); // keeps the filter if the page is refreshed
        } catch (err) {
            if (err.name === 'AbortError') {
                return;
            }
            container.innerHTML = '<div class="alert alert-danger">Could not load tickets. Please try again.</div>';
        } finally {
            if (currentRequest === thisRequest) {
                container.classList.remove('opacity-50');
            }
        }
    }

    // Typing in the search box: wait 300 ms after the last keystroke
    form.querySelector('#Search').addEventListener('input', function () {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(function () { load(buildUrl(1)); }, 300);
    });

    // Changing a dropdown: update immediately
    form.querySelectorAll('select').forEach(function (select) {
        select.addEventListener('change', function () { load(buildUrl(1)); });
    });

    // Pressing Enter or clicking Search
    form.addEventListener('submit', function (event) {
        event.preventDefault();
        clearTimeout(debounceTimer);
        load(buildUrl(1));
    });

    // Clear button
    // Clear button: empty the search box and return every dropdown to its first option
    document.getElementById('clear-filters').addEventListener('click', function () {
        form.querySelectorAll('input[type="search"]').forEach(function (el) { el.value = ''; });
        form.querySelectorAll('select').forEach(function (el) { el.selectedIndex = 0; });
        load(buildUrl(1));
    });

    // Page links inside the replaced fragment (event delegation)
    container.addEventListener('click', function (event) {
        var link = event.target.closest('a[data-page]');
        if (!link || link.closest('.disabled')) {
            return;
        }
        event.preventDefault();
        load(link.href);
    });
})();