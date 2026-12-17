# Gift Happens

Good gifts. Questionable humour. Honest recommendations.

## About

Gift Happens is an independent AI-powered e-commerce
portfolio and learning project that explores a more
personal, transparent and entertaining way to discover gifts.

Instead of browsing endless product categories, users
describe the person they are shopping for, set a budget
and receive personalised product recommendations with
a touch of dry Swiss humour.

Sometimes, the best recommendation is not to buy anything.

## How it works

- Natural language gift discovery
- Personalised AI-powered recommendations
- Budget-aware product filtering
- Transparent price history, where available
- Honest and humorous purchase advice
- Personal Wish Bag
- Direct links to retailer product pages

## Galaxus MCP & Artificial Intelligence

Gift Happens is designed to integrate the official
[Galaxus MCP Server](https://mcp.galaxus.ch/)
for product discovery and product information.

Artificial intelligence interprets user requests,
identifies interests and generates contextual,
humorous recommendations.

Product information, budget validation and business
rules are handled by the backend rather than the AI.

The application runs in demo mode by default.
Live Galaxus integration is subject to authorisation.

## Tech Stack

- C# / ASP.NET Core
- Entity Framework Core
- PostgreSQL
- Next.js / React / TypeScript
- Tailwind CSS / shadcn/ui
- Microsoft.Extensions.AI
- xUnit / Testcontainers
- Docker

## Getting Started

### Prerequisites

- GitHub CLI
- Docker & Docker Compose

### Clone the repository

```bash
gh repo clone NasaboyZ/Gift-Happens
cd Gift-Happens
```

### Start the application

```bash
docker compose up --build
```

### Open the application

- Frontend: http://localhost:3000
- Backend: http://127.0.0.1:5080

### Run and test the demo backend

Compose starts ASP.NET Core and PostgreSQL. The API applies the local demo migration and seeds fictional products on startup. Set `GIFT_API_PORT` when port 5080 is occupied. Check readiness at `/health/ready` and the API contract at `/openapi/v1.json`.

Run the frontend separately with `pnpm --dir src/web install --frozen-lockfile` and `pnpm --dir src/web dev`. Next.js forwards `/api/v1/*` to `http://127.0.0.1:5080`. If you changed the API port, match it when starting the frontend, for example `GIFT_API_ORIGIN=http://127.0.0.1:5081 pnpm --dir src/web dev`.

```bash
curl 'http://127.0.0.1:5080/api/v1/products/demo:espresso-01'
curl -H 'Content-Type: application/json' \
  --data '{"query":"Mein Vater mag Kaffee. Keine Socken.","maxBudgetRappen":8000}' \
  http://127.0.0.1:5080/api/v1/recommendations
```

To run ASP.NET Core on the host, start only PostgreSQL and configure the local demo connection.

```bash
docker compose up -d db
export ConnectionStrings__Catalog='Host=127.0.0.1;Port=54329;Database=gift_happens;Username=gift_happens;Password=gift_happens_dev'
export Catalog__InitializeOnStartup=true
dotnet run --project src/GiftHappens.Api --urls http://127.0.0.1:5080
```

The recommendation API uses the built-in Fake AI. A budget extracted from text is returned as a suggestion. The optional `maxBudgetRappen` request field sets the strict CHF cap. `AI__IntentTimeoutMilliseconds` configures the intent timeout. Live Galaxus and live AI modes require an approved integration.

Run tests with the .NET 10 SDK pinned in `global.json` and Docker running for the PostgreSQL integration tests.

```bash
dotnet restore --locked-mode
dotnet build --no-restore
dotnet test --no-build
```

## Disclaimer

Gift Happens is an independent educational portfolio
project. It is not affiliated with, endorsed by or
operated by Digitec Galaxus AG.
s
No purchases or payment transactions are processed
through this application.
