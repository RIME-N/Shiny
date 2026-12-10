/* Catalogue, fiche produit et contact. Aucune dépendance (le site reste utilisable sans JavaScript). */
(function () {
    'use strict';

    // Le tri s'applique tout de suite ; les champs vides ne polluent pas l'adresse.
    var filters = document.getElementById('filters');
    if (filters) {
        filters.addEventListener('submit', function () {
            Array.prototype.forEach.call(filters.elements, function (el) {
                if (el.name && !el.disabled && el.type !== 'checkbox' && el.value === '') {
                    el.disabled = true;
                }
            });
        });
        var auto = filters.querySelector('[data-autosubmit]');
        if (auto) {
            auto.addEventListener('change', function () { filters.requestSubmit(); });
        }
    }

    // Galerie : un clic sur une miniature change la grande image.
    var main = document.getElementById('gallery-main');
    document.querySelectorAll('[data-gallery-src]').forEach(function (btn) {
        btn.addEventListener('click', function () {
            if (main) { main.src = btn.getAttribute('data-gallery-src'); }
            document.querySelectorAll('[data-gallery-src]').forEach(function (b) { b.classList.remove('active'); });
            btn.classList.add('active');
        });
    });

    // Variantes : prix, stock et quantité maximale suivent l'option choisie.
    var priceEl = document.getElementById('price-value');
    var oldPriceEl = document.getElementById('price-old');   // partie 5 : prix normal barré
    var stockEl = document.getElementById('stock-text');
    var qty = document.getElementById('qty');
    document.querySelectorAll('input[name="variant"]').forEach(function (radio) {
        radio.addEventListener('change', function () {
            if (priceEl) { priceEl.textContent = radio.getAttribute('data-price'); }
            if (oldPriceEl) {
                var old = radio.getAttribute('data-old-price') || '';
                oldPriceEl.textContent = old;
                oldPriceEl.hidden = old === '';
            }
            if (stockEl) {
                stockEl.textContent = radio.getAttribute('data-stock');
                var state = radio.getAttribute('data-state');
                stockEl.className = 'small fw-semibold ' +
                    (state === 'Low' ? 'text-warning-emphasis' : state === 'OutOfStock' ? 'text-danger' : 'text-success');
            }
            if (qty) {
                var max = parseInt(radio.getAttribute('data-max'), 10) || 1;
                qty.max = max;
                qty.disabled = false;
                if (parseInt(qty.value, 10) > max) { qty.value = max; }
            }
        });
    });

    // Compteur de caractères du message de contact.
    document.querySelectorAll('[data-counter]').forEach(function (area) {
        var target = document.querySelector(area.getAttribute('data-counter'));
        var update = function () {
            if (target) { target.textContent = area.value.length + ' / ' + (area.maxLength > 0 ? area.maxLength : 2000); }
        };
        area.addEventListener('input', update);
        update();
    });
})();
