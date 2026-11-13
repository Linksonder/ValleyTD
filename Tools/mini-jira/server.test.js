import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, mkdir, writeFile, readFile, rm } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { createApp, parse } from './server.js';

test('file-backed workflow preserves metadata and rejects stale edits', async t => {
  const root = await mkdtemp(path.join(os.tmpdir(), 'mini-jira-'));
  await mkdir(path.join(root, 'waves'));
  await writeFile(path.join(root, 'waves', '_epic.md'), '---\ntitle: Waves\n---\n');
  const file = path.join(root, 'waves', 'one.md');
  const original = '---\nid: TD-1\ntitle: Test\nstatus: ready\ncustom: keep-me\ndepends_on: [TD-0]\n---\n\n# Body\n';
  await writeFile(file, original);
  const server = await createApp(root);
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  t.after(async () => { await new Promise(resolve => server.close(resolve)); await rm(root, { recursive: true, force: true }); });
  const base = `http://127.0.0.1:${server.address().port}`;
  async function get(route) { return (await fetch(base + route)).json(); }
  async function post(route, value) { return fetch(base + route, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(value) }); }
  assert.equal((await get('/api/board')).stories.length, 1);
  const opened = await get('/api/story?path=waves/one.md');
  const moved = await post('/api/save', { path: 'waves/one.md', version: opened.version, status: 'doing' });
  assert.equal(moved.status, 200);
  const saved = await moved.json();
  assert.equal(parse(saved.text).meta.custom, 'keep-me');
  assert.deepEqual(parse(saved.text).meta.depends_on, ['TD-0']);
  assert.equal(parse(saved.text).body, '\n# Body\n');
  assert.equal((await post('/api/save', { path: 'waves/one.md', version: opened.version, text: original })).status, 409);
  await writeFile(file, saved.text + 'External change\n');
  assert.equal((await post('/api/save', { path: 'waves/one.md', version: saved.version, status: 'done' })).status, 409);
  assert.match(await readFile(file, 'utf8'), /External change/);
  const current = await get('/api/story?path=waves/one.md');
  const parallel = await Promise.all(['done', 'backlog'].map(status => post('/api/save', { path: 'waves/one.md', version: current.version, status })));
  assert.deepEqual(parallel.map(r => r.status).sort(), [200, 409]);
  assert.equal((await post('/api/save', { path: '../outside.md', version: '', status: 'done' })).status, 400);
  assert.equal((await post('/api/create', { kind: 'epic', title: 'Economy' })).status, 200);
  assert.equal((await post('/api/create', { kind: 'story', title: 'New story', epic: 'waves' })).status, 200);
  await writeFile(path.join(root, 'waves', 'broken.md'), 'not frontmatter');
  const board = await get('/api/board');
  assert.equal(board.stories.length, 2); assert.equal(board.errors.length, 1);
  assert.equal((await fetch(base + '/')).status, 200);
});
