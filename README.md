# Gift Happens

Gift Happens ist ein unabhängiger Geschenkberater für die Schweiz. Die lokale Vorschau zeigt die Startseite und stellt den Liveness-Endpunkt der API bereit.

## Voraussetzungen

| Werkzeug | Version und Entscheidung |
| --- | --- |
| .NET | .NET 10 LTS mit dem lokal geprüften SDK 10.0.400. `global.json` erlaubt neuere Patches desselben SDK-Feature-Bands. |
| Node.js und pnpm | Node.js 24 LTS (geprüft mit 24.16.0) und pnpm 12.29.0. `src/web/package.json` hält die pnpm-Version fest. |
| Frontend | Next.js 16.5.3 mit App Router, React 19.3.1 und Tailwind CSS 4.3.3 aus dem stabilen Next.js-Scaffold. Button und Input wurden mit shadcn/ui CLI 4.24.1 und Radix Nova erzeugt. |

## Lokal starten

Starte die API im Repository-Root. Die lokale Listener-Adresse steht auch in `.env.example`.

Mit `docker compose up --build -d` startest du API und PostgreSQL. Für Hot Reload mit der API auf dem Host kannst du nur die Datenbank starten (`docker compose up -d db`). PostgreSQL hört lokal auf Port 54329.

```sh
dotnet restore --locked-mode
dotnet run --project src/GiftHappens.Api --urls http://127.0.0.1:5080
```

Starte das Frontend in einem zweiten Terminal. Verwende pnpm 12.29.0 direkt oder ersetze `pnpm` durch `corepack pnpm`, falls du Corepack installiert hast.

```sh
cd src/web
pnpm install --frozen-lockfile
pnpm dev --hostname 127.0.0.1
```

- Startseite unter <http://127.0.0.1:3000>
- Liveness unter <http://127.0.0.1:5080/health/live> mit HTTP 200 und `Healthy`

## Prüfen

```sh
dotnet build
dotnet test --no-build
cd src/web
pnpm lint
pnpm typecheck
pnpm build
```
