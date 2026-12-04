#!/usr/bin/env node
// Hook PreToolUse (matcher Agent|Task): registra el encargo que el Tech Lead da a cada subagente.
// Salida: AI/prompts/agentes/{fecha}-{agente}-{descripcion}.md  +  AI/prompts/registro.jsonl
import { join } from 'node:path';
import { appendJsonl, promptsDir, readStdinJson, redact, runHook, slug, timestamp, writeText } from './_shared.mjs';

await runHook(async () => {
  const input = await readStdinJson();
  const tool = input.tool_name;
  if (tool !== 'Agent' && tool !== 'Task') return;

  const t = input.tool_input ?? {};
  // El rol del equipo puede venir como subagent_type o como prefijo "[rol]" en la descripción
  // (cuando el agente se lanza como general-purpose cargando .claude/agents/{rol}.md).
  const rolePrefix = /^\[([\w-]+)\]\s*/.exec(t.description || '');
  const agent = rolePrefix?.[1] || t.subagent_type || 'general-purpose';
  const description = (t.description || '').replace(/^\[[\w-]+\]\s*/, '');
  const prompt = redact(t.prompt || '');
  const ts = timestamp();
  const fileName = `${ts.file}-${slug(agent, 30)}-${slug(description)}.md`;
  const relative = `agentes/${fileName}`;

  const meta = [
    `- **Fecha:** ${ts.iso}`,
    `- **Agente:** \`${agent}\``,
    t.model ? `- **Modelo (override):** ${t.model}` : null,
    t.isolation ? `- **Aislamiento:** ${t.isolation}` : null,
    t.run_in_background ? '- **Segundo plano:** sí' : null,
    input.session_id ? `- **Sesión:** ${input.session_id}` : null,
  ].filter(Boolean).join('\n');

  writeText(
    join(promptsDir, relative),
    `# ${description || 'Encargo a subagente'}\n\n${meta}\n\n## Prompt\n\n${prompt}\n`,
  );

  appendJsonl(join(promptsDir, 'registro.jsonl'), {
    ts: ts.iso,
    type: 'agent',
    agent,
    description,
    model: t.model ?? null,
    isolation: t.isolation ?? null,
    file: relative,
    session: input.session_id ?? null,
  });
});
