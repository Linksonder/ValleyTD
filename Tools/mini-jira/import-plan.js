// One-time import; existing files are never overwritten.
import { readFile, mkdir, writeFile } from 'node:fs/promises';
import YAML from 'yaml';
const source = await readFile(new URL('../../PLAN_EN_TICKETS.md', import.meta.url), 'utf8');
const groups = {
  fundament: { title: 'Fundament & balancetools', ids: [1, 2, 3, 4, 11, 12] },
  waves: { title: 'Monsters & computerwaves', ids: [5, 6] },
  singleplayer: { title: 'Singleplayer survival', ids: [7, 8, 13] },
  multiplayer: { title: 'Multiplayer aanvallen & overleven', ids: [9, 10, 14] }
};
async function create(url, text) { try { await writeFile(url, text, { flag: 'wx' }); } catch (e) { if (e.code !== 'EEXIST') throw e; } }
for (const [folder, group] of Object.entries(groups)) {
  const dir = new URL(`tickets/${folder}/`, import.meta.url); await mkdir(dir, { recursive: true });
  await create(new URL('_epic.md', dir), `---\n${YAML.stringify({ title: group.title })}---\n\nOnderdeel van de Valley TD-roadmap. Zie PLAN_EN_TICKETS.md voor spelrichting en open ontwerpvragen.\n`);
  for (const number of group.ids) {
    const id = `TD-${String(number).padStart(3, '0')}`;
    const match = source.match(new RegExp(`### ${id} — ([^\\r\\n]+)\\r?\\n([\\s\\S]*?)(?=\\r?\\n### |\\r?\\n## |$)`));
    if (!match) throw new Error(`Ontbrekend ticket ${id}`);
    const table = source.split('\n').find(line => line.startsWith(`| ${id} |`));
    const cells = table.split('|').map(x => x.trim());
    const depends = [...cells[4].matchAll(/TD-\d+/g)].map(x => x[0]);
    const meta = { id, title: match[1], status: number === 1 ? 'ready' : 'backlog', order: number * 10, depends_on: depends };
    await create(new URL(`${id}.md`, dir), `---\n${YAML.stringify(meta)}---\n${match[2].trim()}\n`);
  }
}
console.log('Roadmap geïmporteerd; bestaande tickets behouden.');
