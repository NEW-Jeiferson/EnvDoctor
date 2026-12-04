# Etapa 1: compila TypeScript (misma versión y modo strict que el CI).
FROM node:26-alpine AS build
WORKDIR /app
COPY tsconfig.json ./
COPY src ./src
RUN npx --yes -p typescript@5 tsc -p tsconfig.json

# Etapa 2: sirve la web con nginx.
FROM nginx:alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY index.html styles.css /usr/share/nginx/html/
COPY --from=build /app/dist /usr/share/nginx/html/dist
