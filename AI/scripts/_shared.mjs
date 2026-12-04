// Utilidades compartidas por los hooks de registro de prompts.
// Los hooks NUNCA deben bloquear a Claude Code: cualquier error se ignora y se sale con código 0.
import { mkdirSync, appendFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const aiDir = resolve(dirname(fileURLToPath(import.meta.url)), '..');
export const promptsDir = join(aiDir, 'prompts');

export async function readStdinJson() {
  const chunks = [];
  for await (const chunk of process.stdin) chunks.push(chunk);
  const raw = Buffer.concat(chunks).toString('utf8').trim();
  return raw ? JSON.parse(raw) : {};
}

/** Enmascara patrones típicos de secretos antes de persistir texto. */
export function redact(text) {
  if (typeof text !== 'string') return text;
  return text
    .replace(/(password|pwd|secret|securitykey|encryptionkey|passphrase|apikey|token|key|clave|contraseña)("?\s*[=:]\s*)"[^"]*"/gi, '$1$2"***"')
    .replace(/(password|pwd|secret|securitykey|encryptionkey|passphrase|apikey|token|key|clave|contraseña)("?\s*[=:]\s*)(?!"\*\*\*")[^\s";,]+/gi, '$1$2***')
    .replace(/\b[0-9a-f]{32,}\b/gi, '***')
    .replace(/\b(eyJ[\w-]{10,}\.){2,4}[\w-]{10,}\b/g, '***jwt***')
    .replace(/\b[A-Za-z0-9+/]{40,}={0,2}\b/g, '***');
}

export function timestamp(date = new Date()) {
  const pad = (n) => String(n).padStart(2, '0');
  return {
    iso: date.toISOString(),
    day: `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`,
    file: `${date.getFullYear()}${pad(date.getMonth() + 1)}${pad(date.getDate())}-${pad(date.getHours())}${pad(date.getMinutes())}${pad(date.getSeconds())}`,
  };
}

export function slug(text, max = 50) {
  return (text || 'sin-descripcion')
    .normalize('NFD').replace(/[̀-ͯ]/g, '')
    .toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '')
    .slice(0, max) || 'sin-descripcion';
}

export function ensureDir(path) {
  mkdirSync(path, { recursive: true });
}

export function appendJsonl(file, record) {
  ensureDir(dirname(file));
  appendFileSync(file, JSON.stringify(record) + '\n', 'utf8');
}

export function writeText(file, content) {
  ensureDir(dirname(file));
  writeFileSync(file, content, 'utf8');
}

export async function runHook(fn) {
  try {
    await fn();
  } catch {
    // Silencioso: el registro es best-effort.
  }
  process.exit(0);
}
