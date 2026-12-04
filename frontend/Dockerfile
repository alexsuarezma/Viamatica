# Contexto de build: carpeta frontend/
FROM node:20-bookworm-slim AS build
WORKDIR /app
# package-lock.json sólo trae los binarios prebuilt de lmdb para win32: en Linux se compilan (node-gyp).
# Si el lock se regenera con los optionalDependencies de linux, esta línea sobra.
RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 make g++ \
    && rm -rf /var/lib/apt/lists/*
COPY package.json package-lock.json .npmrc ./
RUN npm ci
# Binarios nativos de Linux que el lock (generado en Windows) no incluye; mismas versiones que las de win32.
RUN npm install --no-save --no-audit --no-fund \
    @rollup/rollup-linux-x64-gnu@4.18.0 @esbuild/linux-x64@0.21.5 \
    @lmdb/lmdb-linux-x64@3.0.12 @msgpackr-extract/msgpackr-extract-linux-x64@3.0.3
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
