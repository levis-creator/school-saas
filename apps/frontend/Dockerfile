# syntax=docker/dockerfile:1.7
#
# Production image for the school-dashboard Nuxt 4 app (the frontend each
# school's users see at e.g. https://kilimani.soma.co.ke). Multi-stage:
#   1) deps    — restore the full node_modules (incl. devDeps Nuxt needs at build)
#   2) build   — `nuxt build` → .output/server + .output/public
#   3) runtime — minimal Node + only the build artifact
#
# Local dev still uses `pnpm dev` for HMR; this image is for production parity.
#
# Build (from this directory):
#   docker build -t soma-frontend .
# Run:
#   docker run --rm -p 3000:3000 \
#     -e NUXT_API_BASE=https://api.soma.co.ke \
#     -e NUXT_ADMIN_API_BASE=https://admin.soma.co.ke \
#     soma-frontend

ARG NODE_VERSION=22-alpine

FROM node:${NODE_VERSION} AS deps
WORKDIR /app
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml* ./
RUN --mount=type=cache,id=pnpm,target=/pnpm/store \
    pnpm config set store-dir /pnpm/store && \
    pnpm config set fetch-retries 10 && \
    pnpm config set fetch-retry-mintimeout 2000 && \
    pnpm config set fetch-retry-maxtimeout 60000 && \
    pnpm config set network-concurrency 4 && \
    pnpm install --frozen-lockfile

FROM node:${NODE_VERSION} AS build
WORKDIR /app
RUN corepack enable
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# Bump the V8 old-space heap — Nuxt 4 + Vite + the Nuxt UI 4 component
# discovery routinely OOMs at the default ~1.7 GB during `nuxt build`.
ENV NODE_OPTIONS=--max-old-space-size=4096
RUN pnpm build

FROM node:${NODE_VERSION} AS runtime
WORKDIR /app
ENV NODE_ENV=production
ENV NITRO_HOST=0.0.0.0
ENV NITRO_PORT=3000

COPY --from=build /app/.output ./.output

USER node
EXPOSE 3000

HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD wget -qO- http://localhost:3000/ > /dev/null 2>&1 || exit 1

CMD ["node", ".output/server/index.mjs"]
