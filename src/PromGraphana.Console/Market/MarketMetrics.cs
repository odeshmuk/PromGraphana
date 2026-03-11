using Prometheus;

namespace PromGraphana.Market
{
    /// <summary>
    /// Defines all Prometheus metrics for the market data publishing system.
    ///
    /// Prometheus metric types used here:
    ///
    ///   Gauge   — A value that can go up or down (e.g., current price, spread).
    ///             Use for snapshots of current state.
    ///
    ///   Counter — A value that only ever increases (e.g., total updates published).
    ///             Use for cumulative totals. Rate functions in PromQL derive per-second rates.
    ///
    ///   Histogram — Samples observations and counts them in configurable buckets
    ///               (e.g., latency, spread distribution). Enables percentile queries.
    ///
    /// Labels allow a single metric to carry multiple time series, one per label combination.
    /// Here we label by ticker and asset_class so Grafana can filter/group by either.
    ///
    /// Naming convention: {namespace}_{subsystem}_{name}
    ///   market_securities_bid_price_dollars
    ///   market_securities_ask_price_dollars
    ///   etc.
    /// </summary>
    public static class MarketMetrics
    {
        private static readonly string[] Labels = { "ticker", "asset_class" };

        // ── Price gauges ─────────────────────────────────────────────────────────

        /// <summary>Current best bid price for a security.</summary>
        public static readonly Gauge BidPrice = Metrics.CreateGauge(
            "market_securities_bid_price_dollars",
            "Current best bid price in dollars (or base currency)",
            new GaugeConfiguration { LabelNames = Labels });

        /// <summary>Current best ask price for a security.</summary>
        public static readonly Gauge AskPrice = Metrics.CreateGauge(
            "market_securities_ask_price_dollars",
            "Current best ask (offer) price in dollars",
            new GaugeConfiguration { LabelNames = Labels });

        /// <summary>Last traded price for a security.</summary>
        public static readonly Gauge LastPrice = Metrics.CreateGauge(
            "market_securities_last_price_dollars",
            "Last traded price in dollars",
            new GaugeConfiguration { LabelNames = Labels });

        // ── Liquidity metrics ────────────────────────────────────────────────────

        /// <summary>
        /// Bid-ask spread. A key risk and liquidity indicator.
        /// Wide spreads can indicate market stress or low liquidity.
        /// Monitored closely by market risk desks.
        /// </summary>
        public static readonly Gauge BidAskSpread = Metrics.CreateGauge(
            "market_securities_bid_ask_spread_dollars",
            "Bid-ask spread in dollars — a measure of market liquidity",
            new GaugeConfiguration { LabelNames = Labels });

        // ── Volume and throughput ────────────────────────────────────────────────

        /// <summary>
        /// Cumulative traded volume for the session.
        /// In Grafana use rate() to compute volume per second.
        /// </summary>
        public static readonly Gauge TradedVolume = Metrics.CreateGauge(
            "market_securities_volume_units",
            "Cumulative traded volume in units for the current session",
            new GaugeConfiguration { LabelNames = Labels });

        /// <summary>
        /// Total number of price updates published by the feed.
        /// Use rate(market_securities_updates_total[1m]) in PromQL to get updates/sec.
        /// </summary>
        public static readonly Counter UpdatesPublished = Metrics.CreateCounter(
            "market_securities_updates_total",
            "Total number of market data updates published",
            new CounterConfiguration { LabelNames = Labels });

        // ── Publisher health ─────────────────────────────────────────────────────

        /// <summary>
        /// Number of securities actively receiving updates.
        /// A drop here could indicate a feed outage.
        /// </summary>
        public static readonly Gauge ActiveSecurities = Metrics.CreateGauge(
            "market_publisher_active_securities",
            "Number of securities currently receiving price updates");

        /// <summary>
        /// Histogram of bid-ask spreads across all securities.
        /// Allows percentile analysis: e.g., p99 spread across the book.
        /// Buckets chosen to cover typical equity spread ranges (pennies to dollars).
        /// </summary>
        public static readonly Histogram SpreadDistribution = Metrics.CreateHistogram(
            "market_securities_spread_distribution_dollars",
            "Distribution of bid-ask spreads across all securities",
            new HistogramConfiguration
            {
                LabelNames = new[] { "asset_class" },
                Buckets = new[] { 0.001, 0.005, 0.01, 0.05, 0.10, 0.25, 0.50, 1.0, 2.0, 5.0 }
            });

        /// <summary>
        /// Publisher loop duration — how long each full publish cycle takes.
        /// Useful for detecting slowdowns in the feed processing pipeline.
        /// </summary>
        public static readonly Histogram PublishLatency = Metrics.CreateHistogram(
            "market_publisher_cycle_duration_seconds",
            "Time taken for a full publish cycle across all securities",
            new HistogramConfiguration
            {
                Buckets = new[] { 0.001, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1.0 }
            });

        /// <summary>
        /// Records all metric values for a given security snapshot.
        /// </summary>
        public static void Record(MarketData data)
        {
            var labelValues = new[] { data.Ticker, data.AssetClass };

            BidPrice.WithLabels(labelValues).Set(data.Bid);
            AskPrice.WithLabels(labelValues).Set(data.Ask);
            LastPrice.WithLabels(labelValues).Set(data.LastPrice);
            BidAskSpread.WithLabels(labelValues).Set(data.Spread);
            TradedVolume.WithLabels(labelValues).Set(data.Volume);
            UpdatesPublished.WithLabels(labelValues).Inc();
            SpreadDistribution.WithLabels(data.AssetClass).Observe(data.Spread);
        }
    }
}
