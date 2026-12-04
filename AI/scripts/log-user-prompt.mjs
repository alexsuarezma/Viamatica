#!/usr/bin/env node
// Hook UserPromptSubmit: registra cada prompt del usuario en AI/prompts/usuario/{dia}.md (+ registro.jsonl).
// IMPORTANTE: no escribe nada en stdout (en este evento stdout se agrega al contexto de Claude).
import { join } from 'node:path';
import { appendFileSync, existsSync } from 'node:fs';
import { appendJsonl, ensureDir, promptsDir, readStdinJson, redact, runHook, timestamp } from './_shared.mjs';

await runHook(async () => {
  const input = await readStdinJson();
  const prompt = redact((input.prompt || '').trim());
  if (!prompt) return;
  // Las notificaciones de subagentes no son prompts del usuario (y pueden traer datos sensibles).
  if (/<task-notification>|SYSTEM NOTIFICATION/.test(input.prompt || '')) return;

  const ts = timestamp();
  const dir = join(promptsDir, 'usuario');
  ensureDir(dir);
  const file = join(dir, `${ts.day}.md`);
  const header = existsSync(file) ? '' : `# Prompts del usuario — ${ts.day}\n`;
  const quoted = prompt.split(/\r?\n/).map((line) => `> ${line}`).join('\n');

  appendFileSync(file, `${header}\n## ${ts.iso}\n\n${quoted}\n`, 'utf8');

  appendJsonl(join(promptsDir, 'registro.jsonl'), {
    ts: ts.iso,
    type: 'user',
    file: `usuario/${ts.day}.md`,
    chars: prompt.length,
    session: input.session_id ?? null,
  });
});
