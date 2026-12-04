// Favoris (partie 4, lot B). Sans JavaScript, le cœur fonctionne quand même (envoi normal du formulaire).
(function () {
    'use strict';

    // Message vocal pour les lecteurs d'écran.
    var live = document.createElement('div');
    live.className = 'visually-hidden';
    live.setAttribute('role', 'status');
    live.setAttribute('aria-live', 'polite');
    document.body.appendChild(live);

    function updateCount(count) {
        document.querySelectorAll('[data-favorites-count]').forEach(function (el) {
            el.textContent = count;
            el.hidden = count === 0;
        });
    }

    function setState(form, isFavorite) {
        var btn = form.querySelector('button.shiny-heart');
        if (!btn) { return; }
        btn.classList.toggle('is-active', isFavorite);
        btn.setAttribute('aria-pressed', isFavorite ? 'true' : 'false');
        var label = isFavorite ? btn.dataset.labelOn : btn.dataset.labelOff;
        btn.setAttribute('aria-label', label);
        var text = btn.querySelector('.shiny-heart-text');
        if (text) { text.textContent = label; }
    }

    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.hasAttribute('data-favorite-form')) { return; }
        if (!window.fetch) { return; }               // ancien navigateur : envoi normal
        event.preventDefault();

        var btn = form.querySelector('button.shiny-heart');
        if (btn) { btn.disabled = true; }

        fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            headers: { 'X-Requested-With': 'fetch', 'Accept': 'application/json' },
            credentials: 'same-origin'
        }).then(function (response) {
            if (response.redirected || !response.ok) { throw new Error('not-json'); }
            return response.json();
        }).then(function (data) {
            if (data.ok) {
                setState(form, data.isFavorite);
                updateCount(data.count);
            }
            live.textContent = data.message || '';
        }).catch(function () {
            form.submit();                            // session expirée ou erreur : envoi normal
        }).then(function () {
            if (btn) { btn.disabled = false; }
        });
    });

    // Page Mes favoris : « Tout sélectionner ».
    var all = document.querySelector('[data-select-all]');
    if (all) {
        var items = function () { return Array.prototype.slice.call(document.querySelectorAll('[data-select-item]')); };
        all.addEventListener('change', function () {
            items().forEach(function (box) { box.checked = all.checked; });
        });
        document.addEventListener('change', function (event) {
            if (event.target.matches && event.target.matches('[data-select-item]')) {
                var boxes = items();
                all.checked = boxes.length > 0 && boxes.every(function (b) { return b.checked; });
            }
        });
    }
})();
