# Install dependencies only when needed
FROM registry.npd.tcbank.local/base-image/node/node:24-alpine as deps
USER root

WORKDIR /app

COPY package.json yarn.lock* package-lock.json* pnpm-lock.yaml* ./
RUN npm config set strict-ssl false --global
RUN npm install --force

FROM registry.npd.tcbank.local/base-image/node/node:24-alpine AS builder

USER root

WORKDIR /app
COPY --from=deps /app/package.json ./package.json
COPY --from=deps /app/node_modules ./node_modules
COPY . .
RUN npm run build

FROM registry.npd.tcbank.local/base-image/node/node:24-alpine as runner
WORKDIR /app

ENV NODE_ENV production

USER root
RUN apk update && apk upgrade --no-cache
COPY --from=builder /app/next.config.ts ./
COPY --from=builder /app/public ./public
COPY --from=builder /app/.next ./.next
COPY --from=builder /app/node_modules ./node_modules
COPY --from=builder /app/package.json ./package.json

RUN rm -rf /usr/local/lib/node_modules/npm \
  /usr/local/bin/npm \
  /usr/local/bin/npx || true

RUN chgrp -R 0 /app && chmod -R 755 /app

ENV NEXT_TELEMETRY_DISABLED 1

EXPOSE 8080

CMD ["yarn", "start"]

