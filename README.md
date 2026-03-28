# BlockBeat API

BlockBeat is a **cryptocurrency market API** built with **ASP.NET Core (.NET 10.0)**. It exposes **versioned REST** endpoints backed by the [CoinCap API](https://coincap.io/) and pushes **live updates** to clients via **SignalR**. The solution uses a small **clean architecture** split: Domain, Application, Infrastructure, and the web host.

## Features

- **REST API (v1)** — Paginated asset lists with optional search, single-asset lookup by CoinCap id, and a compact dashboard payload for widgets.
- **Price alerts** — Create threshold rules (above / below) per CoinCap asset id; triggers are pushed over SignalR with a cooldown between repeat fires.
- **SignalR groups** — Clients can subscribe per asset for targeted `ReceiveAssetUpdate` streams, and per `ownerKey` for private-style alert delivery.
- **Real-time updates** — A background worker polls every 2 seconds, broadcasts a global dashboard snapshot, fans out per-asset updates to groups, and evaluates alerts.
- **Live market data** — CoinCap integration for ranks, prices, 24h change, volume, market cap, supply, and related fields.
- **Degraded mode** — If CoinCap is unreachable or returns unusable data, the API falls back to mock assets so demos and development keep working.
- **OpenAPI** — In Development, the generated document is served for tooling and client generation (see below).
- **CORS** — Default policy allows any origin with credentials enabled, aimed at local development and SignalR in the browser.

## Architecture

| Project | Role |
|--------|------|
| **BlockBeat.Domain** | Core entities (e.g. `CryptoAsset`, `PriceAlert`). |
| **BlockBeat.Application** | Use cases, DTOs, interfaces; no infrastructure details. |
| **BlockBeat.Infrastructure** | CoinCap HTTP client, in-memory alert storage, mapping into domain models. |
| **BlockBeat.Api** | Controllers, SignalR hub, hosted ticker worker, DI composition. |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Run locally

```bash
git clone https://github.com/sandotech/BlockBeat-restapi.git
cd BlockBeat-restapi
dotnet restore
cd BlockBeat.Api
dotnet run
```

The app listens on the URLs shown in the console (from `launchSettings.json`, often `http://localhost:5078` and/or `https://localhost:7121`).

### OpenAPI (Development only)

When `ASPNETCORE_ENVIRONMENT=Development`, the OpenAPI description is mapped by the framework (typically at **`/openapi/v1.json`**). Use it with your preferred OpenAPI UI or code generators.

## REST API (`/api/v1/crypto`)

All routes below are relative to the host root (no trailing slash required).

| Method | Path | Description |
|--------|------|-------------|
| `GET` | `/api/v1/crypto/dashboard` | Top **5** assets (same shape as the live ticker snapshot). |
| `GET` | `/api/v1/crypto/assets` | Paged list. Query: `limit` (default 20, max 100), `offset` (default 0), optional `search`. |
| `GET` | `/api/v1/crypto/assets/{id}` | One asset by CoinCap **id** (e.g. `bitcoin`, `ethereum`). Returns **404** if not found. |

### Paged list response (`CryptoAssetsPageDto`)

```json
{
  "items": [ /* array of CryptoAssetDto */ ],
  "limit": 20,
  "offset": 0,
  "count": 20
}
```

### Asset payload (`CryptoAssetDto`)

```json
{
  "id": "bitcoin",
  "rank": 1,
  "symbol": "BTC",
  "name": "Bitcoin",
  "priceUsd": 65000.50,
  "changePercent24Hr": -2.1,
  "volumeUsd24Hr": 28000000000,
  "marketCapUsd": 1200000000000,
  "supply": 19600000,
  "maxSupply": 21000000,
  "vwap24Hr": 64800,
  "explorer": "https://blockchain.info/",
  "timestamp": "2024-03-20T10:00:00Z"
}
```

Numeric fields may be `null` when the upstream provider omits them. `timestamp` is set when the row was produced (fetch time), not chain time.

## REST API — price alerts (`/api/v1/alerts`)

Alerts are stored **in memory** (restart clears them). Use a stable **`ownerKey`** (for example a UUID you generate in the client) to list alerts and to subscribe on SignalR.

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/api/v1/alerts` | Create an alert. Body: `assetId`, `thresholdUsd`, `direction` (`above` / `below`), optional `ownerKey`. |
| `GET` | `/api/v1/alerts/{id}` | Get one alert by id. |
| `GET` | `/api/v1/alerts?ownerKey=...` | **Required** query `ownerKey`; lists alerts for that key. |
| `DELETE` | `/api/v1/alerts/{id}` | Remove an alert. **404** if it does not exist. |

**Rules:** `direction` is `above` (fires when price **≥** threshold) or `below` (fires when price **≤** threshold). After a fire, the same alert waits **45 seconds** before it can fire again. `ownerKey` must match `^[a-zA-Z0-9_-]+$`, max length **128**.

Example create body:

```json
{
  "assetId": "bitcoin",
  "thresholdUsd": 50000,
  "direction": "above",
  "ownerKey": "client-generated-id-01"
}
```

## SignalR

| Item | Value |
|------|--------|
| Hub URL | `/crypto-hub` |

### Server → client events

| Event | When | Payload |
|-------|------|---------|
| `ReceivePrices` | Every ticker tick (~2s) | `CryptoAssetDto[]` — top **5** dashboard assets (same as `GET /api/v1/crypto/dashboard`). |
| `ReceiveAssetUpdate` | Every tick, for assets you subscribed to via the hub | `CryptoAssetDto` — latest quote for that asset. |
| `ReceiveAlert` | When a price alert’s condition is met (respecting cooldown) | `PriceAlertTriggeredNotificationDto` (alert id, asset ids, symbol, name, `priceUsd`, `thresholdUsd`, `direction`, `ownerKey`, `triggeredAtUtc`). |

Notifications are sent to the **`asset:{coincapId}`** group (e.g. watchers of `bitcoin`) and, if the alert has an `ownerKey`, also to **`alerts:{ownerKey}`**.

### Client → server (hub methods)

Call these after `connection.start()`:

| Method | Arguments | Purpose |
|--------|-----------|---------|
| `SubscribeToAsset` | CoinCap asset id, e.g. `"bitcoin"` | Join `asset:bitcoin`; receive `ReceiveAssetUpdate` and alert fan-out for that asset. |
| `UnsubscribeFromAsset` | Same id | Leave the group. |
| `SubscribeToAlerts` | Your `ownerKey` string | Join `alerts:{ownerKey}`; receive `ReceiveAlert` for alerts you created with that key. |
| `UnsubscribeFromAlerts` | `ownerKey` | Leave the owner group. |

Subscriptions for asset groups are tracked per connection; disconnect removes them from the tracker.

Example (browser / Node):

```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:5078/crypto-hub")
    .configureLogging(signalR.LogLevel.Information)
    .build();

connection.on("ReceivePrices", (assets) => {
    console.log("Market snapshot:", assets);
});

connection.on("ReceiveAssetUpdate", (asset) => {
    console.log("Asset tick:", asset.id, asset.priceUsd);
});

connection.on("ReceiveAlert", (payload) => {
    console.warn("Alert:", payload);
});

async function start() {
    try {
        await connection.start();
        const ownerKey = "my-stable-owner-key-01";
        await connection.invoke("SubscribeToAsset", "bitcoin");
        await connection.invoke("SubscribeToAlerts", ownerKey);
        console.log("SignalR connected.");
    } catch (err) {
        console.error(err);
        setTimeout(start, 5000);
    }
}

start();
```

## Project structure (API layer)

- **`BlockBeat.Api/Controllers/CryptoController.cs`** — Market REST under `api/v1/crypto`.
- **`BlockBeat.Api/Controllers/AlertsController.cs`** — Alert REST under `api/v1/alerts`.
- **`BlockBeat.Api/Hubs/CryptoHub.cs`** — SignalR hub (groups and subscriptions).
- **`BlockBeat.Api/Services/CryptoTickerWorker.cs`** — Polls market data, broadcasts dashboard, fans out asset groups, runs alert evaluation.
- **`BlockBeat.Api/Services/AssetGroupSubscriptionTracker.cs`** — Reference-counted asset group membership per connection.
- **`BlockBeat.Api/Services/AlertSignalRPublisher.cs`** — Pushes `ReceiveAlert` to SignalR groups.
- **`BlockBeat.Infrastructure/Services/InMemoryPriceAlertRepository.cs`** — In-memory alert persistence.

## License

Specify your license here (e.g. MIT) when you publish the repo.
