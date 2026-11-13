const $ = id => document.getElementById(id);
const columns = { backlog: 'Backlog', ready: 'Ready', doing: 'Bezig', done: 'Klaar' };
let data, active, kind, refreshing = false, lastBoard = '';
async function api(url, body) {
  const response = await fetch(url, body === undefined ? {} : { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  const result = await response.json();
  if (!response.ok) throw new Error(result.error || 'Verbinding mislukt.');
  return result;
}
function el(tag, text, cls) { const node = document.createElement(tag); if (text !== undefined) node.textContent = text; if (cls) node.className = cls; return node; }
function epicTitle(id) { return data.epics.find(e => e.id === id)?.title || id; }
function options(select, epics, all = false) {
  const old = select.value; select.replaceChildren();
  if (all) select.append(new Option('Alle epics', ''));
  for (const epic of epics) select.append(new Option(epic.title, epic.id));
  if ([...select.options].some(o => o.value === old)) select.value = old;
}
function render() {
  $('project').textContent = data.project; $('folder').textContent = data.folder;
  options($('filter'), data.epics, true); options($('epic'), data.epics);
  $('board').replaceChildren();
  const stories = data.stories.filter(s => !$('filter').value || s.epic === $('filter').value);
  $('counts').textContent = `${stories.length} stories · ${data.epics.length} epics`;
  for (const [status, label] of Object.entries(columns)) {
    const section = el('section', undefined, 'column');
    const list = stories.filter(s => s.status === status);
    section.append(el('h2', `${label}  ${list.length}`));
    section.addEventListener('dragover', e => { e.preventDefault(); });
    section.addEventListener('drop', async e => {
      e.preventDefault(); const story = data.stories.find(s => s.path === e.dataTransfer.getData('text/plain'));
      if (story && story.status !== status) await move(story, status);
    });
    for (const story of list) {
      const card = el('article', undefined, 'card'); card.draggable = true;
      card.addEventListener('dragstart', e => e.dataTransfer.setData('text/plain', story.path));
      card.append(el('small', epicTitle(story.epic), 'tag'));
      const open = el('button', story.title, 'card-title'); open.onclick = () => openStory(story); card.append(open);
      card.append(el('small', String(story.id || story.path), 'ticket-id'));
      const select = el('select'); select.setAttribute('aria-label', `Status van ${story.title}`);
      for (const [key, title] of Object.entries(columns)) select.append(new Option(title, key));
      select.value = status; select.onchange = () => move(story, select.value); card.append(select);
      section.append(card);
    }
    if (!list.length) section.append(el('p', 'Nog geen stories', 'empty'));
    $('board').append(section);
  }
}
async function refresh(force = false) {
  if (refreshing) return; refreshing = true;
  try {
    const next = await api('/api/board'); const fingerprint = JSON.stringify(next);
    data = next;
    if (force || fingerprint !== lastBoard) { render(); lastBoard = fingerprint; }
    $('message').textContent = data.errors.join('\n');
    if (active && data.stories.find(s => s.path === active.path)?.version !== active.version) $('editorMessage').textContent = 'Dit bestand is buiten de editor gewijzigd. Je tekst blijft staan. Kopieer je wijzigingen of laad de nieuwste versie.';
  } catch (e) { $('message').textContent = e.message; }
  finally { refreshing = false; }
}
async function move(story, status) {
  try { await api('/api/save', { path: story.path, version: story.version, status }); await refresh(true); }
  catch (e) { alert(e.message); await refresh(true); }
}
async function openStory(story) {
  try { const result = await api(`/api/story?path=${encodeURIComponent(story.path)}`); active = { path: story.path, ...result }; $('text').value = result.text; $('editorTitle').textContent = story.title; $('editorMessage').textContent = ''; $('editor').showModal(); }
  catch (e) { $('message').textContent = e.message; }
}
$('editor').addEventListener('cancel', e => { if (active && $('text').value !== active.text && !confirm('Niet-opgeslagen tekst sluiten?')) e.preventDefault(); });
$('editor').querySelector('form').addEventListener('submit', e => { if (active && $('text').value !== active.text && !confirm('Niet-opgeslagen tekst sluiten?')) e.preventDefault(); });
$('editor').addEventListener('close', () => { active = null; });
$('save').onclick = async () => {
  const button = $('save'); button.disabled = true;
  try { const result = await api('/api/save', { path: active.path, version: active.version, text: $('text').value }); Object.assign(active, result); $('editorMessage').textContent = 'Opgeslagen.'; await refresh(true); }
  catch (e) { $('editorMessage').textContent = e.message; }
  finally { button.disabled = false; }
};
$('reload').onclick = async () => {
  if ($('text').value !== active.text && !confirm('Je eigen wijzigingen vervangen? Kopieer ze eerst als je ze wilt bewaren.')) return;
  try { const result = await api(`/api/story?path=${encodeURIComponent(active.path)}`); Object.assign(active, result); $('text').value = result.text; $('editorMessage').textContent = 'Nieuwste versie geladen.'; }
  catch (e) { $('editorMessage').textContent = e.message; }
};
function create(type) { kind = type; $('createTitle').textContent = type === 'epic' ? 'Nieuwe epic' : 'Nieuwe story'; $('epicLabel').hidden = type === 'epic'; $('epic').required = type === 'story'; $('title').value = ''; $('createMessage').textContent = ''; $('create').showModal(); $('title').focus(); }
$('newEpic').onclick = () => create('epic');
$('newStory').onclick = () => create('story');
$('cancelCreate').onclick = () => $('create').close();
$('createForm').onsubmit = async e => {
  e.preventDefault(); const button = e.submitter; button.disabled = true;
  try { const result = await api('/api/create', { kind, title: $('title').value, epic: $('epic').value }); $('create').close(); await refresh(true); if (kind === 'story') await openStory(data.stories.find(s => s.path === result.path)); }
  catch (error) { $('createMessage').textContent = error.message; }
  finally { button.disabled = false; }
};
$('filter').onchange = render;
window.addEventListener('beforeunload', e => { if (active && $('text').value !== active.text) { e.preventDefault(); e.returnValue = ''; } });
await refresh(); setInterval(() => refresh(), 3000);
