# Contexto de build: carpeta frontend/
FROM node:20-bookworm-slim AS build
WORKDIR /app
# package-lock.json ya incluye los binarios nativos de Linux (rollup, esbuild, lmdb, msgpackr-extract):
# npm ci los instala sin compilar nada.
COPY package.json package-lock.json .npmrc ./
RUN npm ci --no-audit --no-fund
COPY . .
# appconfig.production.json usa base vacía: todo va por el mismo origen (nginx)
RUN npx ng build --configuration production

FROM nginx:alpine AS final
ENV TZ=America/Guayaquil
RUN apk add --no-cache tzdata
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY nginx-security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
HEALTHCHECK --interval=30s --timeout=3s CMD wget -qO- http://127.0.0.1/ >/dev/null || exit 1
