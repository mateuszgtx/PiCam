'use strict';
const $ = id => document.getElementById(id);
const base = '/api/catalog/photos';
const match = location.pathname.match(/^\/catalog\/photos\/(\d+)\/?$/);
const id = match ? match[1] : null;
const adding = /^\/catalog\/new\/?$/.test(location.pathname);
let entry = null;
function notice(message, kind = 'danger') {
    const el = $('notice'); el.textContent = message; el.className = 'alert alert-' + kind;
    if (kind === 'danger') el.scrollIntoView({block: 'nearest'});
}
function clearNotice() { $('notice').className = 'alert d-none'; }
function busy(value) { $('loading').classList.toggle('d-none', !value); }
async function api(url, options = {}) {
    const response = await fetch(url, { credentials: 'same-origin', ...options });
    if (response.status === 204) return null;
    const body = await response.json().catch(() => null);
    if (!response.ok) {
        const error = new Error(response.status === 401 ? 'Najpierw zaloguj się w panelu kamery, a następnie wróć do katalogu.' : body?.message || (response.status === 400 ? 'Sprawdź poprawność danych.' : `Błąd HTTP ${response.status}`));
        error.fields = body?.errors || {}; throw error;
    }
    return body;
}
function showError(error) { notice(error.message || 'Nie udało się połączyć z kamerą.'); }
function imageUrl(id) { return `${base}/${encodeURIComponent(id)}/image`; }
function card(item) {
    const fragment = $('item-template').content.cloneNode(true);
    const image = fragment.querySelector('img'); image.src = imageUrl(item.id); image.alt = item.title;
    image.addEventListener('error', () => { image.hidden = true; });
    fragment.querySelector('h2').textContent = item.title;
    fragment.querySelector('p').textContent = item.description || 'Brak opisu';
    fragment.querySelector('.badge').hidden = !item.favorite;
    fragment.querySelector('small').textContent = item.fileName;
    fragment.querySelector('a').href = `/catalog/photos/${encodeURIComponent(item.id)}`;
    return fragment;
}
let listRequest = 0;
async function loadList() {
    const seq = ++listRequest; busy(true); clearNotice();
    try {
        const query = new URLSearchParams({ q: $('search').value, favorite: String($('favorites').checked) });
        const items = await api(`${base}?${query}`);
        if (seq !== listRequest) return;
        $('items').replaceChildren(...items.map(card)); $('empty').hidden = items.length > 0;
    } catch (error) { if (seq === listRequest) showError(error); }
    finally { if (seq === listRequest) busy(false); }
}
function fieldError(field, message) {
    const control = $(field === 'fileName' ? 'file' : field);
    const feedback = $(field + '-error');
    if (control && feedback) { control.classList.add('is-invalid'); feedback.textContent = message; }
}
function clearFields() { document.querySelectorAll('.is-invalid').forEach(el => el.classList.remove('is-invalid')); }
async function loadEditor() {
    busy(true); $('save').disabled = true;
    try {
        if (adding) {
            const files = await api('/api/catalog/files');
            $('file').add(new Option('Wybierz plik…', ''));
            files.forEach(name => $('file').add(new Option(name, name)));
            if (!files.length) notice('Brak zdjęć w pamięci. Zrób zdjęcie lub skopiuj plik do katalogu kamery.', 'warning');
        } else {
            entry = await api(`${base}/${id}`);
            $('form-heading').textContent = 'Szczegóły i edycja zdjęcia'; $('file-field').hidden = true;
            $('title').value = entry.title; $('description').value = entry.description; $('favorite').checked = entry.favorite;
            $('preview-col').hidden = false; $('delete').hidden = false;
            $('photo-info').textContent = entry.fileName + ' • Wpis: ' + new Date(entry.createdUtc).toLocaleString('pl-PL');
            $('photo').addEventListener('error', () => { $('photo').hidden = true; $('image-missing').hidden = false; });
            $('photo').src = imageUrl(id);
        }
        $('save').disabled = false;
    } catch (error) { showError(error); } finally { busy(false); }
}
async function save(event) {
    event.preventDefault(); clearFields(); clearNotice();
    const payload = { fileName: adding ? $('file').value : entry?.fileName, title: $('title').value.trim(), description: $('description').value.trim(), favorite: $('favorite').checked };
    let valid = true;
    if (adding && !payload.fileName) { fieldError('fileName', 'Wybierz zdjęcie.'); valid = false; }
    if (!payload.title || payload.title.length > 100) { fieldError('title', 'Tytuł musi mieć 1–100 znaków.'); valid = false; }
    if (payload.description.length > 500) { fieldError('description', 'Opis może mieć maksymalnie 500 znaków.'); valid = false; }
    if (!valid) return;
    $('save').disabled = true; $('delete').disabled = true; busy(true);
    try {
        const result = await api(adding ? base : `${base}/${id}`, {method: adding ? 'POST' : 'PUT', headers: {'Content-Type': 'application/json'}, body: JSON.stringify(payload)});
        if (adding) { location.assign(`/catalog/photos/${result.id}?saved=1`); return; }
        entry = result; notice('Zapisano zmiany.', 'success');
    } catch (error) { Object.entries(error.fields || {}).forEach(([key, messages]) => fieldError(key, messages[0])); showError(error); }
    finally { $('save').disabled = false; $('delete').disabled = false; busy(false); }
}
async function remove() {
    if (!confirm('Usunąć wpis z katalogu? Oryginalny plik zostanie zachowany.')) return;
    $('delete').disabled = true; $('save').disabled = true; busy(true);
    try { await api(`${base}/${id}`, {method: 'DELETE'}); location.assign('/catalog?deleted=1'); }
    catch (error) { showError(error); $('delete').disabled = false; $('save').disabled = false; busy(false); }
}
if (adding || id) {
    $('form-view').hidden = false; $('editor').addEventListener('submit', save); $('delete').addEventListener('click', remove);
    loadEditor().then(() => { if (entry && new URLSearchParams(location.search).has('saved')) notice('Dodano wpis.', 'success'); });
} else {
    $('list-view').hidden = false; $('filter').addEventListener('submit', event => { event.preventDefault(); loadList(); });
    loadList().then(() => { if (new URLSearchParams(location.search).has('deleted') && $('notice').classList.contains('d-none')) notice('Usunięto wpis.', 'success'); });
}
