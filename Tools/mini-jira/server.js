import http from 'node:http';
import { readFile, writeFile, readdir, mkdir, realpath } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash, randomUUID } from 'node:crypto';
import YAML from 'yaml';

const here = path.dirname(fileURLToPath(import.meta.url));
const statuses = ['backlog', 'ready', 'doing', 'done'];
export const hash = text => createHash('sha256').update(text).digest('hex');
export function parse(text) {
  const match = /^(?:\uFEFF)?---\r?\n([\s\S]*?)\r?\n---(?:\r?\n|$)/.exec(text);
  if (!match) throw new Error('YAML metadata tussen --- regels ontbreekt.');
  const doc = YAML.parseDocument(match[1]);
  if (doc.errors.length) throw new Error(doc.errors[0].message);
  const meta = doc.toJS();
  if (!meta || typeof meta !== 'object' || Array.isArray(meta)) throw new Error('Metadata moet een object zijn.');
  if (typeof meta.title !== 'string' || !meta.title.trim()) throw new Error('Titel ontbreekt.');
  return { meta, doc, body: text.slice(match[0].length), prefix: match[0] };
}
function fail(message, status = 400) { return Object.assign(new Error(message), { status }); }
export async function createApp(folder) {
  await mkdir(folder, { recursive: true });
  const root = await realpath(folder);
  let queue = Promise.resolve();
  const serial = fn => { const result = queue.then(fn); queue = result.catch(() => {}); return result; };
  async function safe(relative) {
    if (typeof relative !== 'string' || !relative.endsWith('.md') || relative.includes('\\')) throw fail('Ongeldig bestand.');
    const target = path.resolve(root, relative);
    if (!target.startsWith(root + path.sep)) throw fail('Bestand buiten project.');
    const resolved = await realpath(target);
    if (!resolved.startsWith(root + path.sep)) throw fail('Bestand buiten project.');
    return resolved;
  }
  async function board() {
    const epics = [], stories = [], errors = [];
    for (const entry of await readdir(root, { withFileTypes: true })) {
      if (!entry.isDirectory() || entry.name.startsWith('.')) continue;
      const epic = { id: entry.name, title: entry.name };
      epics.push(epic);
      for (const file of await readdir(path.join(root, entry.name), { withFileTypes: true })) {
        if (!file.isFile() || !file.name.endsWith('.md')) continue;
        const relative = `${entry.name}/${file.name}`;
        try {
          const text = await readFile(await safe(relative), 'utf8');
          const { meta, body } = parse(text);
          if (file.name === '_epic.md') { epic.title = meta.title; epic.body = body; continue; }
          if (!statuses.includes(meta.status)) throw new Error('Onbekende status. Gebruik backlog, ready, doing of done.');
          stories.push({ ...meta, epic: entry.name, path: relative, version: hash(text) });
        } catch (e) { errors.push(`${relative}: ${e.message}`); }
      }
    }
    stories.sort((a, b) => (Number(a.order) || 0) - (Number(b.order) || 0) || a.path.localeCompare(b.path));
    return { project: path.basename(root), folder: root, epics, stories, errors };
  }
  return http.createServer(async (req, res) => {
    const json = (code, value) => { res.writeHead(code, { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' }); res.end(JSON.stringify(value)); };
    try {
      const url = new URL(req.url, 'http://localhost');
      if (req.method === 'GET' && url.pathname === '/api/board') return json(200, await board());
      if (req.method === 'GET' && url.pathname === '/api/story') {
        const text = await readFile(await safe(url.searchParams.get('path')), 'utf8');
        return json(200, { text, version: hash(text) });
      }
      if (req.method === 'POST' && url.pathname.startsWith('/api/')) {
        if (req.headers.origin && req.headers.origin !== `http://${req.headers.host}`) throw fail('Andere origin geweigerd.', 403);
        if (!req.headers['content-type']?.startsWith('application/json')) throw fail('JSON vereist.', 415);
        let raw = ''; for await (const chunk of req) { raw += chunk; if (Buffer.byteLength(raw) > 1_000_000) throw fail('Ticket te groot.', 413); }
        const input = JSON.parse(raw);
        const result = await serial(async () => {
          if (url.pathname === '/api/create') {
            if (!['epic', 'story'].includes(input.kind) || typeof input.title !== 'string' || !input.title.trim()) throw fail('Titel en type vereist.');
            const id = randomUUID();
            let relative;
            if (input.kind === 'epic') {
              const slug = input.title.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') || 'epic';
              const dir = `${slug}-${id.slice(0, 8)}`;
              await mkdir(path.join(root, dir)); relative = `${dir}/_epic.md`;
            } else {
              const existing = (await board()).epics.find(e => e.id === input.epic);
              if (!existing) throw fail('Kies een bestaande epic.');
              // Resolve the epic via its metadata file to reject symlinks outside the root.
              await safe(`${existing.id}/_epic.md`);
              relative = `${existing.id}/${id}.md`;
            }
            const meta = input.kind === 'epic' ? { title: input.title.trim() } : { id: `ST-${id.slice(0, 8)}`, title: input.title.trim(), status: 'backlog', order: 100 };
            await writeFile(path.join(root, relative), `---\n${YAML.stringify(meta)}---\n\n## Doel\n\n\n## Acceptatiecriteria\n\n- \n`, { flag: 'wx' });
            return { path: relative };
          }
          if (url.pathname !== '/api/save') throw fail('Onbekende actie.', 404);
          const file = await safe(input.path);
          const current = await readFile(file, 'utf8');
          if (hash(current) !== input.version) throw fail('Bestand is gewijzigd. Je tekst blijft bewaard; laad de nieuwste versie voordat je opnieuw opslaat.', 409);
          let next;
          if (input.status !== undefined) {
            if (!statuses.includes(input.status)) throw fail('Onbekende status.');
            const parsed = parse(current); parsed.doc.set('status', input.status);
            next = `---\n${parsed.doc.toString()}---\n${parsed.body}`;
          } else {
            if (typeof input.text !== 'string') throw fail('Tekst ontbreekt.');
            const parsed = parse(input.text);
            if (!statuses.includes(parsed.meta.status)) throw fail('Ongeldige status.');
            next = input.text;
          }
          // Best effort optimistic concurrency for external editors; keep the check adjacent to the write.
          if (hash(await readFile(file, 'utf8')) !== input.version) throw fail('Bestand is ondertussen gewijzigd.', 409);
          await writeFile(file, next, 'utf8');
          return { text: next, version: hash(next) };
        });
        return json(200, result);
      }
      const assets = { '/': ['index.html', 'text/html'], '/app.js': ['app.js', 'text/javascript'], '/style.css': ['style.css', 'text/css'] };
      if (req.method !== 'GET' || !assets[url.pathname]) return json(404, { error: 'Niet gevonden.' });
      const [file, type] = assets[url.pathname];
      res.writeHead(200, { 'Content-Type': `${type}; charset=utf-8`, 'Cache-Control': 'no-store' });
      res.end(await readFile(path.join(here, 'public', file)));
    } catch (e) { json(e.status || (e.code === 'ENOENT' ? 404 : 400), { error: e.message }); }
  });
}
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const folder = path.resolve(process.argv[2] || path.join(here, 'tickets'));
  const server = await createApp(folder);
  const port = Number(process.env.PORT || 3210);
  server.on('error', e => { console.error(e.message); process.exitCode = 1; });
  server.listen(port, '127.0.0.1', () => console.log(`Mini Jira: http://127.0.0.1:${port}\nProject: ${folder}`));
}
