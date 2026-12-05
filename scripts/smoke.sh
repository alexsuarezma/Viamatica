#!/usr/bin/env bash
# Smoke test del stack desplegado (nginx + API).
#   1. GET /health -> 200
#   2. Login de administrador01 (contraseña desde la variable de entorno ADMIN_PASSWORD) -> JWE de 5 partes
#   3. GET /api/services/app/Welcome/GetSummary con el token -> 200
#   4. POST /api/TokenAuth/Logout y el mismo token -> 401
# Sale con 0 si todo pasa y 1 si algo falla. Nunca imprime la contraseña ni el token.
# Uso: ADMIN_PASSWORD='...' ./scripts/smoke.sh [http://localhost:4200]
# Requiere: curl. Usa jq o python3 si están; si no, extrae el token con sed.
set -uo pipefail

BASE_URL="${1:-http://localhost:4200}"
BASE_URL="${BASE_URL%/}"
USER_NAME="${SMOKE_USER:-administrador01}"
TIMEOUT="${SMOKE_TIMEOUT:-30}"
failures=0
tmp="$(mktemp)"
trap 'rm -f "$tmp"' EXIT

ok()   { printf '[OK]    %s\n' "$1"; }
fail() { printf '[FALLA] %s\n' "$1"; failures=$((failures + 1)); }
check() { if [ "$1" = "$2" ]; then ok "$3 -> $1"; else fail "$3 -> $1 (se espera $2)"; fi; }

# http METHOD PATH [TOKEN] [BODY_FILE]: imprime el código HTTP; el cuerpo queda en $tmp.
http() {
  local args=(-s -o "$tmp" -w '%{http_code}' --max-time "$TIMEOUT" -X "$1")
  [ -n "${3:-}" ] && args+=(-H "Authorization: Bearer $3")
  [ -n "${4:-}" ] && args+=(-H 'Content-Type: application/json' --data-binary "@$4")
  curl "${args[@]}" "$BASE_URL$2" || printf '000'
}

# Prueba jq, luego python3 y por último sed; usa el primero que devuelva algo
# (en Windows "python3" puede ser el alias de la Microsoft Store, que no hace nada).
extract_token() {
  local t=""
  if command -v jq >/dev/null 2>&1; then
    t="$(jq -r '.result.accessToken // empty' "$tmp" 2>/dev/null)"
  fi
  if [ -z "$t" ] && command -v python3 >/dev/null 2>&1; then
    t="$(python3 -c 'import json,sys; print((json.load(open(sys.argv[1])).get("result") or {}).get("accessToken") or "")' "$tmp" 2>/dev/null)"
  fi
  if [ -z "$t" ]; then
    t="$(tr -d '\r\n' < "$tmp" | sed -n 's/.*"accessToken" *: *"\([^"]*\)".*/\1/p')"
  fi
  printf '%s' "$t"
}

echo "Smoke contra $BASE_URL"

# 1. Health
check "$(http GET /health)" 200 "GET /health"

# 2. Login (el cuerpo se arma en un archivo temporal para no exponer la contraseña en la línea de comandos)
if [ -z "${ADMIN_PASSWORD:-}" ]; then
  fail "La variable de entorno ADMIN_PASSWORD no está definida"
  exit 1
fi
body="$(mktemp)"
trap 'rm -f "$tmp" "$body"' EXIT
esc_pwd="$(printf '%s' "$ADMIN_PASSWORD" | sed -e 's/\\/\\\\/g' -e 's/"/\\"/g')"
printf '{"userNameOrEmailAddress":"%s","password":"%s","rememberClient":false}' "$USER_NAME" "$esc_pwd" > "$body"
unset esc_pwd
status="$(http POST /api/TokenAuth/Authenticate "" "$body")"
rm -f "$body"
token=""
[ "$status" = "200" ] && token="$(extract_token)"
if [ -z "$token" ]; then
  fail "POST /api/TokenAuth/Authenticate ($USER_NAME) -> $status"
  echo "Resultado: $failures falla(s)"
  exit 1
fi
ok "POST /api/TokenAuth/Authenticate ($USER_NAME) -> $status"
parts="$(printf '%s' "$token" | awk -F. '{print NF}')"
check "$parts" 5 "Partes del token (JWE)"

# 3. Endpoint autenticado
check "$(http GET /api/services/app/Welcome/GetSummary "$token")" 200 "GET Welcome/GetSummary con token"

# 4. Logout y token revocado
status="$(http POST /api/TokenAuth/Logout "$token")"
if [ "$status" = "200" ] || [ "$status" = "204" ]; then ok "POST /api/TokenAuth/Logout -> $status"; else fail "POST /api/TokenAuth/Logout -> $status"; fi
check "$(http GET /api/services/app/Welcome/GetSummary "$token")" 401 "El mismo token tras el logout"
unset token

if [ "$failures" -gt 0 ]; then echo "Resultado: $failures falla(s)"; exit 1; fi
echo "Resultado: smoke OK"
exit 0
