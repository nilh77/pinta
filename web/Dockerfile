# The web app for the Demo environment on Railway (docs/deploy-railway.md). Build context: web/.
FROM node:24-slim AS base
ENV NEXT_TELEMETRY_DISABLED=1
RUN corepack enable
WORKDIR /app

FROM base AS build
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY . .
# Next.js fixes the /api and /hangfire rewrites at build time, so the API's private address is a build argument.
ARG API_URL
ENV API_URL=$API_URL
# Optional visit analytics (Umami): also fixed at build time; without them no script is loaded.
ARG UMAMI_SCRIPT_URL
ARG UMAMI_WEBSITE_ID
ENV UMAMI_SCRIPT_URL=$UMAMI_SCRIPT_URL UMAMI_WEBSITE_ID=$UMAMI_WEBSITE_ID
RUN test -n "$API_URL" && pnpm build

FROM base
ENV NODE_ENV=production
COPY --from=build /app ./
USER node
EXPOSE 3000
CMD ["sh", "-c", "pnpm start -p ${PORT:-3000}"]
