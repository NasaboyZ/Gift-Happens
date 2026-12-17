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
- Backend: http://localhost:8080

## Disclaimer

Gift Happens is an independent educational portfolio
project. It is not affiliated with, endorsed by or
operated by Digitec Galaxus AG.
s
No purchases or payment transactions are processed
through this application.
