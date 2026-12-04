#!/usr/bin/env node
// Copia .claude/agents y .claude/skills a AI/agents y AI/skills (entregable "skills y prompts usados")
// y regenera AI/prompts/INDICE.md a partir de registro.jsonl.
// Uso: node AI/scripts/sync-ai-folder.mjs
import { cpSync, existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { aiDir, promptsDir } from './_shared.mjs';

const root = resolve(aiDir, '..');
const pairs = [
  [join(root, '.claude', 'agents'), join(aiDir, 'agents')],
  [join(root, '.claude', 'skills'), join(aiDir, 'skills')],
];

for (const [from, to] of pairs) {
  if (!existsSync(from)) continue;
  rmSync(to, { recursive: true, force: true });
  cpSync(from, to, { recursive: true });
  console.log(`✔ ${from} → ${to}`);
}

const settings = join(root, '.claude', 'settings.json');
if (existsSync(settings)) {
  cpSync(settings, join(aiDir, 'settings.json'));
  console.log('✔ .claude/settings.json → AI/settings.json');
}

const registry = join(promptsDir, 'registro.jsonl');
if (existsSync(registry)) {
  const rows = readFileSync(registry, 'utf8').split('\n').filter(Boolean).map((l) => {
    try { return JSON.parse(l); } catch { return null; }
  }).filter(Boolean);

  const agents = rows.filter((r) => r.type === 'agent');
  const users = rows.filter((r) => r.type === 'user');
  const byAgent = agents.reduce((acc, r) => ((acc[r.agent] = (acc[r.agent] || 0) + 1), acc), {});

  const lines = [
    '# Índice de prompts',
    '',
    `Generado: ${new Date().toISOString()} · Prompts del usuario: ${users.length} · Encargos a subagentes: ${agents.length}`,
    '',
    '## Encargos por agente',
    '',
    '| Agente | Encargos |',
    '|---|---|',
    ...Object.entries(byAgent).sort((a, b) => b[1] - a[1]).map(([a, n]) => `| \`${a}\` | ${n} |`),
    '',
    '## Cronología de encargos',
    '',
    '| Fecha | Agente | Descripción | Archivo |',
    '|---|---|---|---|',
    ...agents.map((r) => `| ${r.ts} | \`${r.agent}\` | ${(r.description || '').replace(/\|/g, '\\|')} | [${r.file}](${r.file}) |`),
    '',
  ];
  writeFileSync(join(promptsDir, 'INDICE.md'), lines.join('\n'), 'utf8');
  console.log('✔ AI/prompts/INDICE.md');
}
