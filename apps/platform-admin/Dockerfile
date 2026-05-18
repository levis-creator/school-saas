# syntax=docker/dockerfile:1.7
#
# Production image for the platform-admin Nuxt 4 app. Multi-stage:
#   1) deps    — restore the full node_modules (incl. devDeps Nuxt needs at build)
#   2) build   — `nuxt build` → .output/server + .output/public
#   3) runtime — minimal Node + only the build artifact + production node_modules
#
# Local dev still uses `pnpm dev` for HMR; this image is for production parity
# (Cloud Run / Fly / Render / self-hosted Kubernetes).
#
# Build (from this directory):
#   docker build -t soma-platform-admin .
# Run:
#   docker run --rm -p 3002:3000 \
#     -e NUXT_PUBLIC_API_BASE=https://api.soma.co.ke \
#     -e NUXT_IMPERSONATION_TICKET_SECRET=<32-char-secret> \
#     -e NUXT_SCHOOL_URL_TEMPLATE='https://{subdomain}.soma.co.ke' \
#     soma-platform-admin

ARG NODE_VERSION=22-alpine

# ---------- Stage 1: install (incl. dev deps needed for `nuxt build`) ----------
FROM node:${NODE_VERSION} AS deps
WORKDIR /app
# corepack ships with Node and pins pnpm to the version declared in package.json
# (packageManager field). Avoids "wrong pnpm version" drift between hosts.
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml* ./
# --frozen-lockfile fails fast if pnpm-lock.yaml drifts from package.json,
# catching dependency-spec mistakes at build time instead of in production.
RUN --mount=type=cache,id=pnpm,target=/pnpm/store \
    pnpm config set store-dir /pnpm/store && \
    pnpm config set fetch-retries 10 && \
    pnpm config set fetch-retry-mintimeout 2000 && \
    pnpm config set fetch-retry-maxtimeout 60000 && \
    pnpm config set network-concurrency 4 && \
    pnpm install --frozen-lockfile

# ---------- Stage 2: build (`nuxt build` produces .output/) ----------
FROM node:${NODE_VERSION} AS build
WORKDIR /app
RUN corepack enable
COPY --from=deps /app/node_modules ./node_modules
COPY . .
# Bump the V8 old-space heap — Nuxt 4 + Vite + the Nuxt UI 4 component
# discovery routinely OOMs at the default ~1.7 GB during `nuxt build`.
ENV NODE_OPTIONS=--max-old-space-size=4096
# Nitro's node-server preset is the default; bakes the full server into
# .output/server/index.mjs so the runtime stage doesn't need pnpm.
RUN pnpm build

# ---------- Stage 3: runtime (minimal) ----------
# Node only — no pnpm, no source, no devDeps. `.output` is self-contained.
FROM node:${NODE_VERSION} AS runtime
WORKDIR /app
ENV NODE_ENV=production
# Nitro reads these. 0.0.0.0 is required to accept traffic from outside the
# container; PORT defaults to 3000 inside the container (map externally as
# you like — platform-admin conventionally runs on 3002 in dev).
ENV NITRO_HOST=0.0.0.0
ENV NITRO_PORT=3000

COPY --from=build /app/.output ./.output

# Non-root user — the node:alpine image ships with a `node` user (uid 1000).
USER node
EXPOSE 3000

# Lightweight liveness probe — Nuxt serves a 200 at /; tune for the route
# tree if you add a dedicated /healthz later.
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD wget -qO- http://localhost:3000/ > /dev/null 2>&1 || exit 1

CMD ["node", ".output/server/index.mjs"]
