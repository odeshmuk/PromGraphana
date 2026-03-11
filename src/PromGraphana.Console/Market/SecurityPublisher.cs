using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace PromGraphana.Market
{
    /// <summary>
    /// Simulates a bulk market security publisher — the core component of a
    /// market data distribution system in an investment bank.
    ///
    /// In production, this would:
    ///   1. Connect to an upstream feed (Bloomberg, Refinitiv, exchange direct)
    ///   2. Normalise the incoming data into a canonical format
    ///   3. Publish to downstream consumers (trading systems, risk engines, GUIs)
    ///      via a message bus (e.g., Solace, Kafka, internal pub/sub)
    ///   4. Emit metrics on throughput, latency, and data quality
    ///
    /// This simulation generates realistic-looking price movements using a simple
    /// random walk, similar to a Geometric Brownian Motion model used in quant finance.
    /// </summary>
    public class SecurityPublisher
    {
        private readonly Random _rng = new Random();
        private readonly List<MarketData> _securities;

        // How often to publish a full cycle of updates (milliseconds).
        // In production this might be sub-millisecond; here we use 500ms for demo visibility.
        private const int PublishIntervalMs = 500;

        public SecurityPublisher()
        {
            // Seed the universe of securities across three asset classes.
            // A real trading desk might have thousands of securities per asset class.
            _securities = new List<MarketData>
            {
                // ── Equities (US large-cap) ──────────────────────────────────────
                CreateEquity("AAPL", 185.00),
                CreateEquity("MSFT", 415.00),
                CreateEquity("GS",   425.00),
                CreateEquity("JPM",  200.00),
                CreateEquity("BAC",   37.50),
                CreateEquity("C",     64.00),

                // ── Foreign Exchange (major pairs) ───────────────────────────────
                // FX has very tight spreads (pips) and extreme liquidity
                CreateFx("EUR/USD", 1.0875),
                CreateFx("GBP/USD", 1.2650),
                CreateFx("USD/JPY", 149.50),
                CreateFx("USD/CHF", 0.8920),

                // ── Fixed Income (US Treasuries) ─────────────────────────────────
                // Bond prices quoted as percentage of face value
                CreateBond("UST 2Y",  99.50),
                CreateBond("UST 5Y",  98.25),
                CreateBond("UST 10Y", 96.75),
                CreateBond("UST 30Y", 92.00),
            };

            MarketMetrics.ActiveSecurities.Set(_securities.Count);
        }

        /// <summary>
        /// Runs the publish loop until cancellation is requested.
        /// Each cycle simulates receiving updated prices from a market feed
        /// and recording the corresponding Prometheus metrics.
        /// </summary>
        public void Run(CancellationToken cancellationToken)
        {
            var sw = new Stopwatch();

            while (!cancellationToken.IsCancellationRequested)
            {
                sw.Restart();

                // Simulate bulk update — all securities updated in a single cycle.
                // In a real system this represents a snapshot/heartbeat from the feed.
                foreach (var security in _securities)
                {
                    UpdatePrice(security);
                    MarketMetrics.Record(security);
                }

                sw.Stop();
                MarketMetrics.PublishLatency.Observe(sw.Elapsed.TotalSeconds);

                // Log a sample to the console so the user can see activity
                var sample = _securities[_rng.Next(_securities.Count)];
                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] {sample.Ticker,-12} " +
                    $"Bid={sample.Bid,9:F4}  Ask={sample.Ask,9:F4}  " +
                    $"Spread={sample.Spread,7:F4}  Vol={sample.Volume,10:N0}  " +
                    $"Updates={sample.UpdateCount,6}");

                // Wait for the next publish interval (minus time already spent)
                var remaining = PublishIntervalMs - (int)sw.ElapsedMilliseconds;
                if (remaining > 0)
                {
                    try { Thread.Sleep(remaining); }
                    catch (ThreadInterruptedException) { break; }
                }

                if (cancellationToken.IsCancellationRequested) break;
            }
        }

        // ── Price simulation ─────────────────────────────────────────────────────

        /// <summary>
        /// Applies a small random walk to the price — a simplified version of the
        /// Geometric Brownian Motion (GBM) model:
        ///
        ///   S(t+dt) = S(t) * exp((mu - 0.5*sigma^2)*dt + sigma*W(t))
        ///
        /// where sigma (volatility) differs by asset class:
        ///   Equities: ~30bps per tick  (volatile)
        ///   FX:       ~2bps per tick   (very liquid, tight)
        ///   Bonds:    ~5bps per tick   (rate-sensitive)
        /// </summary>
        private void UpdatePrice(MarketData data)
        {
            double sigma = GetVolatility(data.AssetClass);
            double move = 1.0 + ((_rng.NextDouble() * 2) - 1) * sigma;

            data.LastPrice = Math.Round(data.LastPrice * move, 4);
            data.Bid = Math.Round(data.LastPrice - GetHalfSpread(data.AssetClass), 4);
            data.Ask = Math.Round(data.LastPrice + GetHalfSpread(data.AssetClass), 4);

            // Occasionally widen the spread to simulate a stressed market
            if (_rng.NextDouble() < 0.02) // 2% chance per tick
            {
                double stressMultiplier = 2.0 + _rng.NextDouble() * 3.0; // 2x–5x spread
                data.Bid = Math.Round(data.LastPrice - GetHalfSpread(data.AssetClass) * stressMultiplier, 4);
                data.Ask = Math.Round(data.LastPrice + GetHalfSpread(data.AssetClass) * stressMultiplier, 4);
            }

            // Simulate cumulative volume (increases each tick)
            data.Volume += (long)(_rng.NextDouble() * 10000);
            data.UpdateCount++;
        }

        private double GetVolatility(string assetClass)
        {
            switch (assetClass)
            {
                case "Equity":      return 0.003;  // 30bps
                case "FX":          return 0.0002; // 2bps
                case "FixedIncome": return 0.0005; // 5bps
                default:            return 0.001;
            }
        }

        private double GetHalfSpread(string assetClass)
        {
            switch (assetClass)
            {
                case "Equity":      return 0.01;   // $0.01 half-spread (1 cent)
                case "FX":          return 0.0002; // 2 pips
                case "FixedIncome": return 0.0625; // 1/16 point (typical for Treasuries)
                default:            return 0.01;
            }
        }

        // ── Factory helpers ──────────────────────────────────────────────────────

        private static MarketData CreateEquity(string ticker, double price) =>
            new MarketData
            {
                Ticker = ticker,
                AssetClass = "Equity",
                LastPrice = price,
                Bid = price - 0.01,
                Ask = price + 0.01,
                Volume = 0,
                UpdateCount = 0
            };

        private static MarketData CreateFx(string pair, double rate) =>
            new MarketData
            {
                Ticker = pair,
                AssetClass = "FX",
                LastPrice = rate,
                Bid = rate - 0.0002,
                Ask = rate + 0.0002,
                Volume = 0,
                UpdateCount = 0
            };

        private static MarketData CreateBond(string name, double price) =>
            new MarketData
            {
                Ticker = name,
                AssetClass = "FixedIncome",
                LastPrice = price,
                Bid = price - 0.0625,
                Ask = price + 0.0625,
                Volume = 0,
                UpdateCount = 0
            };
    }
}
