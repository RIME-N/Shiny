/* Shiny Beauty Assistant : widget de discussion. Texte toujours inséré via textContent (jamais innerHTML). */
(function () {
    'use strict';

    var root = document.getElementById('shiny-chat');
    if (!root) { return; }

    var toggle = document.getElementById('shiny-chat-toggle');
    var panel = document.getElementById('shiny-chat-panel');
    var closeBtn = document.getElementById('shiny-chat-close');
    var resetBtn = document.getElementById('shiny-chat-reset');
    var log = document.getElementById('shiny-chat-log');
    var form = document.getElementById('shiny-chat-form');
    var input = document.getElementById('shiny-chat-input');
    var sendBtn = document.getElementById('shiny-chat-send');

    var sendUrl = root.dataset.sendUrl;
    var csrfHeader = root.dataset.csrfHeader;
    var csrfToken = root.dataset.csrfToken;
    var maxLength = parseInt(root.dataset.maxLength, 10) || 500;
    var STORE_KEY = 'shiny-chat-v1';
    var HISTORY_SENT = 8;
    var WELCOME = 'Bonjour, je suis Shiny Beauty Assistant ✨ Je peux vous conseiller en maquillage et vous aider à trouver un produit de la boutique. Que cherchez-vous ?';

    // Conversation temporaire : en mémoire + sessionStorage (disparaît à la fermeture de l'onglet).
    var state = { open: false, messages: [] }; // messages : { role: 'user'|'assistant'|'error', content, products }
    var pending = false;

    function load() {
        try {
            var raw = sessionStorage.getItem(STORE_KEY);
            if (raw) {
                var parsed = JSON.parse(raw);
                if (parsed && Array.isArray(parsed.messages)) { state = { open: !!parsed.open, messages: parsed.messages }; }
            }
        } catch (e) { /* stockage indisponible : la conversation reste en mémoire */ }
    }

    function save() {
        try { sessionStorage.setItem(STORE_KEY, JSON.stringify(state)); } catch (e) { /* ignoré */ }
    }

    function isSafePath(value) {
        return typeof value === 'string' && value.charAt(0) === '/' && value.charAt(1) !== '/';
    }

    function addBubble(kind, text) {
        var div = document.createElement('div');
        div.className = 'shiny-chat-msg ' + kind;
        div.textContent = text;
        log.appendChild(div);
        return div;
    }

    function addProducts(products) {
        if (!Array.isArray(products) || products.length === 0) { return; }
        var wrap = document.createElement('div');
        wrap.className = 'shiny-chat-products';
        products.forEach(function (p) {
            if (!p || !isSafePath(p.url)) { return; }
            var a = document.createElement('a');
            a.className = 'shiny-chat-product';
            a.href = p.url;

            var img = document.createElement('img');
            img.alt = '';
            img.loading = 'lazy';
            if (isSafePath(p.imageUrl)) { img.src = p.imageUrl; }
            a.appendChild(img);

            var info = document.createElement('span');
            var name = document.createElement('span');
            name.className = 'shiny-chat-product-name';
            name.textContent = String(p.name || '');
            var price = document.createElement('span');
            price.className = 'shiny-chat-product-price';
            price.textContent = String(p.price || '');
            if (p.oldPrice) {
                var old = document.createElement('span');
                old.className = 'shiny-chat-product-old';
                old.textContent = String(p.oldPrice);
                price.appendChild(old);
            }
            var stock = document.createElement('span');
            stock.className = 'shiny-chat-product-stock';
            stock.textContent = p.inStock ? 'Disponible' : 'En rupture de stock';
            info.appendChild(name);
            info.appendChild(price);
            info.appendChild(stock);
            a.appendChild(info);
            wrap.appendChild(a);
        });
        if (wrap.childNodes.length) { log.appendChild(wrap); }
    }

    function scrollDown() { log.scrollTop = log.scrollHeight; }

    function render() {
        log.textContent = '';
        addBubble('is-bot', WELCOME);
        state.messages.forEach(function (m) {
            if (m.role === 'user') { addBubble('is-user', m.content); }
            else if (m.role === 'error') { addBubble('is-error', m.content); }
            else { addBubble('is-bot', m.content); addProducts(m.products); }
        });
        scrollDown();
    }

    function setOpen(open, focus) {
        state.open = open;
        panel.hidden = !open;
        root.classList.toggle('is-open', open);
        toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
        save();
        if (open) { scrollDown(); if (focus) { input.focus(); } }
        else if (focus) { toggle.focus(); }
    }

    function showTyping() {
        var t = document.createElement('div');
        t.className = 'shiny-chat-typing';
        t.setAttribute('role', 'status');
        t.setAttribute('aria-label', "L'assistant réfléchit");
        t.innerHTML = '<span></span><span></span><span></span>'; // contenu statique, sans donnée externe
        log.appendChild(t);
        scrollDown();
        return t;
    }

    function setPending(value) {
        pending = value;
        sendBtn.disabled = value;
        input.disabled = value;
        if (!value) { input.focus(); }
    }

    function historyForServer() {
        return state.messages
            .filter(function (m) { return m.role === 'user' || m.role === 'assistant'; })
            .slice(-HISTORY_SENT)
            .map(function (m) { return { role: m.role, content: m.content }; });
    }

    function fail(text) {
        state.messages.push({ role: 'error', content: text });
        save();
        addBubble('is-error', text);
        scrollDown();
    }

    async function send(text) {
        var history = historyForServer(); // avant d'ajouter le message courant
        state.messages.push({ role: 'user', content: text });
        save();
        addBubble('is-user', text);
        setPending(true);
        var typing = showTyping();
        var headers = { 'Content-Type': 'application/json' };
        headers[csrfHeader] = csrfToken;

        try {
            var response = await fetch(sendUrl, {
                method: 'POST',
                headers: headers,
                credentials: 'same-origin',
                body: JSON.stringify({ message: text, history: history })
            });
            var data = null;
            try { data = await response.json(); } catch (e) { data = null; }
            typing.remove();

            if (response.ok && data && data.ok && data.reply) {
                state.messages.push({ role: 'assistant', content: data.reply, products: data.products || [] });
                save();
                addBubble('is-bot', data.reply);
                addProducts(data.products);
                scrollDown();
            } else if (data && data.error) {
                fail(data.error);
            } else if (response.status === 400) {
                fail('Votre session a expiré : rechargez la page puis réessayez.');
            } else if (response.status === 429) {
                fail('Trop de messages envoyés. Patientez un instant avant de réessayer.');
            } else {
                fail("L'assistant est momentanément indisponible. Réessayez dans un instant.");
            }
        } catch (e) {
            typing.remove();
            fail('Connexion impossible. Vérifiez votre réseau puis réessayez.');
        } finally {
            setPending(false);
        }
    }

    toggle.addEventListener('click', function () { setOpen(true, true); });
    closeBtn.addEventListener('click', function () { setOpen(false, true); });
    resetBtn.addEventListener('click', function () {
        if (pending) { return; }
        state.messages = [];
        save();
        render();
        input.focus();
    });

    panel.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { setOpen(false, true); }
    });

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (pending) { return; }
        var text = input.value.trim();
        if (!text) { fail('Écrivez votre question avant d\'envoyer.'); return; }
        if (text.length > maxLength) { fail('Votre message est trop long (maximum ' + maxLength + ' caractères).'); return; }
        input.value = '';
        input.style.height = 'auto';
        send(text);
    });

    // Entrée envoie, Maj+Entrée saute une ligne ; la zone grandit avec le texte.
    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
            e.preventDefault();
            form.requestSubmit();
        }
    });
    input.addEventListener('input', function () {
        input.style.height = 'auto';
        input.style.height = Math.min(input.scrollHeight, 110) + 'px';
    });

    load();
    render();
    setOpen(state.open, false);
})();
