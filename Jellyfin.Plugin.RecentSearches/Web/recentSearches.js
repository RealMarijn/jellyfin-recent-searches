(function () {
    'use strict';

    const IDLE_MS = 2500;
    const MIN_LENGTH = 2;

    let terms = [];
    let input = null; // the search box of the search page that is open now
    let query = ''; // last known text in that box
    let typedTerm = null; // last term saved from typing during this visit
    let idleTimer = 0;

    // ApiClient.ajax adds the right server address and login for the current user.
    async function call(type, params, body) {
        const client = window.ApiClient;
        const request = { type, url: client.getUrl('RecentSearches', params), dataType: 'json' };
        if (body) {
            request.data = JSON.stringify(body);
            request.contentType = 'application/json';
        }

        try {
            terms = await client.ajax(request);
        } catch (err) {
            console.warn('[RecentSearches] request failed', err);
        }
        render();
    }

    function save() {
        clearTimeout(idleTimer);
        const term = query.trim();
        if (term.length < MIN_LENGTH || term.length > 200) return;
        if (terms.length && terms[0].toLowerCase() === term.toLowerCase()) return;

        // "bat" was saved during a pause and became "batman": keep only the latter.
        const replaces = typedTerm && term.toLowerCase().startsWith(typedTerm.toLowerCase()) ? typedTerm : null;
        typedTerm = term;
        call('POST', null, { Term: term, Replaces: replaces });
    }

    function onInput() {
        query = input.value;
        clearTimeout(idleTimer);
        idleTimer = setTimeout(save, IDLE_MS);
        render();
    }

    function searchFor(term) {
        // Go through the native setter so React notices the change.
        Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(input, term);
        input.dispatchEvent(new Event('input', { bubbles: true }));
        save();
        typedTerm = null; // picked, not typed, so never replace it
    }

    function button(className, text, onClick) {
        const el = document.createElement('button');
        el.type = 'button';
        el.className = className;
        el.textContent = text;
        el.addEventListener('click', onClick);
        return el;
    }

    function render() {
        const page = input && input.closest('#searchPage');
        if (!page) return;

        let section = page.querySelector('.recentSearches');
        if (query.trim() || !terms.length) {
            if (section) section.remove();
            return;
        }

        if (!section) {
            section = document.createElement('div');
            section.className = 'recentSearches verticalSection';
            section.style.textAlign = 'center';
            page.querySelector('.searchFields').after(section);
        }

        const title = document.createElement('h2');
        title.className = 'sectionTitle padded-left padded-right';
        title.textContent = 'Recent searches';

        const rows = terms.map(term => {
            const row = document.createElement('div');
            row.style.cssText = 'display:flex;align-items:center;justify-content:center';

            const pick = button('recentSearchTerm emby-button button-link', term, () => searchFor(term));
            pick.style.cssText = 'padding:.5em 1em;margin-left:2.6em;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap';

            const remove = button('recentSearchRemove paper-icon-button-light', '', () => call('DELETE', { term }));
            remove.title = `Remove "${term}"`;
            remove.setAttribute('aria-label', remove.title);
            remove.style.cssText = 'flex:none;width:2.6em;height:2.6em;padding:0';
            const icon = document.createElement('span');
            icon.className = 'material-icons close';
            icon.setAttribute('aria-hidden', 'true');
            remove.append(icon);

            row.append(pick, remove);
            return row;
        });

        const clear = button('recentSearchClear emby-button button-link', 'Clear all', () => call('DELETE'));
        clear.style.cssText = 'padding:.5em 1em;opacity:.7';

        section.replaceChildren(title, ...rows, clear);
    }

    // The web client swaps pages without reloading, so watch for the search box coming and going.
    function checkPage() {
        const found = document.querySelector('#searchPage:not(.hide) #searchTextInput');
        if (found === input) return;

        if (input) save(); // left the page, usually by opening a result
        input = found;
        typedTerm = null;
        query = found ? found.value : '';

        if (found) {
            found.addEventListener('input', onInput);
            found.addEventListener('keydown', e => { if (e.key === 'Enter') save(); });
            terms = []; // may be another user than last time
            call('GET');
        }
    }

    new MutationObserver(checkPage).observe(document.body, {
        childList: true, subtree: true, attributes: true, attributeFilter: ['class']
    });
    document.addEventListener('visibilitychange', () => {
        if (document.hidden && input) save();
    });
    checkPage();
})();
