# PromGraphana — Market Data Metrics Demo

A .NET Framework 4.8 console application demonstrating Prometheus metrics and Grafana dashboards
in an investment banking context: a **bulk market security publisher**.

## Architecture

```
┌─────────────────────────────────────┐
│  .NET Framework 4.8 Console App     │
│                                     │
│  SecurityPublisher                  │
│    └─ simulates market data feed    │
│         ↓                           │
│  MarketMetrics (prometheus-net)     │
│    └─ records Gauges, Counters,     │
│       Histograms                    │
│         ↓                           │
│  MetricsServer                      │
│    └─ HTTP :9091/metrics            │
└─────────────────────────────────────┘
         ↑ scrape every 5s
┌─────────────────────────────────────┐
│  Prometheus (Docker)                │
│    └─ stores time-series data       │
│    └─ UI at http://localhost:9090   │
└─────────────────────────────────────┘
         ↑ PromQL queries
┌─────────────────────────────────────┐
│  Grafana (Docker)                   │
│    └─ dashboards at :3000           │
│    └─ auto-provisioned datasource   │
│    └─ auto-provisioned dashboard    │
└─────────────────────────────────────┘
```

## Prerequisites

- .NET Framework 4.8 SDK (Windows) or Mono (Mac/Linux)
- Docker Desktop
- NuGet (for restoring packages)

## Quick Start

```bash
# 1. Start Prometheus + Grafana
docker compose up -d

# 2. Build the console app
msbuild PromGraphana.sln /p:Configuration=Release
# or open in Visual Studio and press F5

# 3. Run the app
./src/PromGraphana.Console/bin/Release/PromGraphana.Console.exe

# 4. Open Grafana
open http://localhost:3000   # admin / admin
```

## Key Concepts

### Prometheus Metric Types

| Type | Usage in this demo | Example |
|------|-------------------|---------|
| **Gauge** | Current prices, spreads, active securities | `market_securities_last_price_dollars` |
| **Counter** | Total updates published (monotonically increasing) | `market_securities_updates_total` |
| **Histogram** | Spread distribution, publish latency | `market_securities_spread_distribution_dollars` |

### Useful PromQL Queries

```promql
# Current bid-ask spreads for all equities
market_securities_bid_ask_spread_dollars{asset_class="Equity"}

# Updates per second over the last minute
rate(market_securities_updates_total[1m])

# 99th percentile spread across all securities
histogram_quantile(0.99, rate(market_securities_spread_distribution_dollars_bucket[5m]))

# Publisher cycle latency p95
histogram_quantile(0.95, rate(market_publisher_cycle_duration_seconds_bucket[1m]))
```

### Investment Banking Context

**Market Data Publisher** — receives price updates from upstream feeds (exchanges, brokers,
aggregators) and distributes them to downstream consumers (trading systems, risk engines,
front-office GUIs). Key metrics to monitor:

- **Bid-Ask Spread**: Liquidity indicator. Wide spreads signal market stress.
- **Update Rate**: Feed health. A drop indicates connectivity issues.
- **Active Securities**: Feed coverage. Unexpected drops indicate outages.
- **Publish Latency**: Timeliness. High latency means stale prices reach traders.

## Securities Simulated

| Ticker | Asset Class | Notes |
|--------|------------|-------|
| AAPL, MSFT, GS, JPM, BAC, C | Equity | US large-cap equities |
| EUR/USD, GBP/USD, USD/JPY, USD/CHF | FX | Major currency pairs |
| UST 2Y/5Y/10Y/30Y | Fixed Income | US Treasury bonds |

## Ports

| Service | Port | URL |
|---------|------|-----|
| .NET metrics endpoint | 9091 | http://localhost:9091/metrics |
| Prometheus | 9090 | http://localhost:9090 |
| Grafana | 3000 | http://localhost:3000 |
