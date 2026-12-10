// Tests du widget (chatbot.js) avec jsdom. Le balisage est lu dans la vraie vue Default.cshtml ;
// fetch est simulé : aucun appel réseau, aucune clé Groq.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { JSDOM } from 'jsdom';

const root = new URL('../../Shiny.Web/', import.meta.url);
const script = readFileSync(new URL('wwwroot/js/chatbot.js', root), 'utf8');
const view = readFileSync(new URL('Views/Shared/Components/Chatbot/Default.cshtml', root), 'utf8');

const markup = view
    .replace(/^@model.*$/m, '')
    .replace(/@\*[\s\S]*?\*@/g, '')
    .replace('@Model.SendUrl', '/Chatbot/Send')
    .replace('@Model.CsrfHeader', 'X-CSRF-TOKEN')
    .replace('@Model.CsrfToken', 'token-test')
    .replaceAll('@Model.MaxMessageLength', '50');

const tick = () => new Promise((r) => setTimeout(r, 0));
const json = (status, body) => ({ ok: status >= 200 && status < 300, status, json: async () => body });

function setup(fetchImpl) {
    const dom = new JSDOM(`<!doctype html><body>${markup}</body>`, { url: 'https://localhost/', runScripts: 'outside-only', pretendToBeVisual: true });
    const calls = [];
    dom.window.fetch = (url, init) => { calls.push({ url, init, body: JSON.parse(init.body) }); return fetchImpl(url, init); };
    dom.window.eval(script);
    const d = dom.window.document;
    return {
        dom, calls, d,
        panel: d.getElementById('shiny-chat-panel'),
        toggle: d.getElementById('shiny-chat-toggle'),
        close: d.getElementById('shiny-chat-close'),
        reset: d.getElementById('shiny-chat-reset'),
        log: d.getElementById('shiny-chat-log'),
        input: d.getElementById('shiny-chat-input'),
        form: d.getElementById('shiny-chat-form'),
        async say(text) {
            d.getElementById('shiny-chat-input').value = text;
            d.getElementById('shiny-chat-form').requestSubmit();
            await tick(); await tick();
        }
    };
}

const ok = (reply, products = []) => async () => json(200, { ok: true, reply, products });

test('1. ouverture et fermeture du widget, conversation conservée', async () => {
    const w = setup(ok('Bonjour !'));
    assert.equal(w.panel.hidden, true);
    w.toggle.click();
    assert.equal(w.panel.hidden, false);
    assert.equal(w.toggle.getAttribute('aria-expanded'), 'true');
    await w.say('Salut');
    w.close.click();
    assert.equal(w.panel.hidden, true);
    w.toggle.click();
    assert.match(w.log.textContent, /Salut/);
    assert.match(w.log.textContent, /Bonjour !/);
});

test('2-3. envoi d\'un message avec jeton CSRF, indicateur puis réponse affichée', async () => {
    let release;
    const w = setup(() => new Promise((r) => { release = () => r(json(200, { ok: true, reply: 'Voici mes conseils', products: [] })); }));
    w.toggle.click();
    w.input.value = 'Un fond de teint ?';
    w.form.requestSubmit();
    await tick();
    assert.ok(w.log.querySelector('.shiny-chat-typing'), 'indicateur de chargement visible');
    assert.equal(w.calls[0].init.headers['X-CSRF-TOKEN'], 'token-test');
    assert.equal(w.calls[0].url, '/Chatbot/Send');
    release(); await tick(); await tick();
    assert.equal(w.log.querySelector('.shiny-chat-typing'), null);
    assert.match(w.log.textContent, /Un fond de teint \?/);
    assert.match(w.log.textContent, /Voici mes conseils/);
});

test('4. le contexte est renvoyé au message suivant (derniers messages, sans le message courant)', async () => {
    const w = setup(ok('Quel est votre type de peau ?'));
    w.toggle.click();
    await w.say('Je cherche un fond de teint');
    assert.deepEqual(w.calls[0].body.history, []);
    await w.say('Peau sèche');
    assert.deepEqual(w.calls[1].body.history, [
        { role: 'user', content: 'Je cherche un fond de teint' },
        { role: 'assistant', content: 'Quel est votre type de peau ?' }
    ]);
    assert.equal(w.calls[1].body.message, 'Peau sèche');
});

test('5. message vide : pas d\'appel réseau', async () => {
    const w = setup(ok('x'));
    w.toggle.click();
    await w.say('   ');
    assert.equal(w.calls.length, 0);
    assert.match(w.log.textContent, /Écrivez votre question/);
});

test('6. message trop long : pas d\'appel réseau', async () => {
    const w = setup(ok('x'));
    w.toggle.click();
    await w.say('a'.repeat(51));
    assert.equal(w.calls.length, 0);
    assert.match(w.log.textContent, /trop long/);
});

test('erreur renvoyée par le serveur (ex. Groq 429) et erreur réseau : message clair', async () => {
    const w = setup(async () => json(422, { ok: false, error: 'Patientez une minute puis réessayez.' }));
    w.toggle.click();
    await w.say('Bonjour');
    assert.match(w.log.querySelector('.is-error').textContent, /Patientez une minute/);

    const n = setup(async () => { throw new TypeError('network'); });
    n.toggle.click();
    await n.say('Bonjour');
    assert.match(n.log.querySelector('.is-error').textContent, /Connexion impossible/);
    assert.equal(n.input.disabled, false, 'la saisie est réactivée après l\'erreur');
});

test('sécurité : la réponse du modèle est du texte, jamais du HTML ; liens non sûrs ignorés', async () => {
    const evil = '<img src=x onerror="alert(1)"><script>alert(2)</script>';
    const w = setup(ok(evil, [
        { id: 1, name: '<b>Rouge</b>', price: '25,000 DT', oldPrice: '30,000 DT', imageUrl: '/images/a.png', url: '/Catalog/Details/1', inStock: true },
        { id: 2, name: 'Piège', price: '1 DT', imageUrl: 'javascript:alert(1)', url: 'javascript:alert(1)', inStock: false }
    ]));
    w.toggle.click();
    await w.say('test');
    const bot = w.log.querySelector('.is-bot:last-of-type, .shiny-chat-msg.is-bot:nth-last-child(2)');
    assert.equal(w.log.querySelectorAll('.shiny-chat-msg img, .shiny-chat-msg script').length, 0);
    assert.ok(w.log.textContent.includes(evil), 'affiché tel quel, en texte');
    const cards = w.log.querySelectorAll('a.shiny-chat-product');
    assert.equal(cards.length, 1, 'le lien javascript: est ignoré');
    assert.equal(cards[0].getAttribute('href'), '/Catalog/Details/1');
    assert.equal(cards[0].querySelector('b'), null, 'le nom n\'est pas interprété comme HTML');
    assert.match(cards[0].textContent, /25,000 DT/);
    assert.ok(bot !== undefined);
});

test('nouvelle conversation : efface l\'échange', async () => {
    const w = setup(ok('Réponse'));
    w.toggle.click();
    await w.say('Question');
    w.reset.click();
    assert.doesNotMatch(w.log.textContent, /Question/);
    assert.match(w.log.textContent, /Shiny Beauty Assistant/);
});
