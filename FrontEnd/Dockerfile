# syntax=docker/dockerfile:1
# ---------------------------------------------------------------------------
# FinSight frontend (Angular 17) → built and served by nginx.
# The `docker` build configuration keeps environment.ts (apiUrl '/api'), so the
# SPA talks to the backend via nginx's reverse proxy on the same origin.
# ---------------------------------------------------------------------------

# ---- Build stage ----------------------------------------------------------
FROM node:20-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npx ng build --configuration docker

# ---- Runtime stage (nginx) ------------------------------------------------
FROM nginx:alpine AS final
# Angular browser builder emits to dist/frontend
COPY --from=build /app/dist/frontend /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
