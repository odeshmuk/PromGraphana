using System;
using System.Threading;
using PromGraphana.Infrastructure;
using PromGraphana.Market;

namespace PromGraphana
{
    /// <summary>
    /// Entry point for the PromGraphana demo application.
    ///
    /// This console app simulates an investment bank's market data publishing system,
    /// exposing Prometheus metrics that can be visualised in Grafana.
    ///
    /// Architecture overview:
    ///   ┌─────────────────────────────────────────┐
    ///   │  Console App (this process)             │
    ///   │                                         │
    ///   │  SecurityPublisher ──► MarketMetrics    │
    ///   │         │                    │          │
    ///   │   (simulates market)  (prometheus-net)  │
    ///   │                             │           │
    ///   │                    HTTP :9090/metrics   │
    ///   └─────────────────────────────────────────┘
    ///          ▲
    ///   Prometheus scrapes /metrics every 15s
    ///          ▲
    ///   Grafana queries Prometheus for dashboards
    ///
    /// How to run:
    ///   1. dotnet build  (or open in Visual Studio)
    ///   2. docker compose up -d
    ///   3. Run the console app
    ///   4. Open Grafana at http://localhost:3000 (admin/admin)
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=======================================================");
            Console.WriteLine("  PromGraphana - Market Data Metrics Demo");
            Console.WriteLine("  Investment Banking Security Publisher");
            Console.WriteLine("=======================================================");
            Console.WriteLine();

            // Start the Prometheus metrics HTTP endpoint.
            // Prometheus will scrape http://localhost:9091/metrics
            var metricsServer = new MetricsServer(port: 9091);
            metricsServer.Start();

            Console.WriteLine($"[INFO] Prometheus metrics endpoint: http://localhost:9091/metrics");
            Console.WriteLine($"[INFO] Grafana dashboard:           http://localhost:3000");
            Console.WriteLine($"[INFO] Prometheus UI:               http://localhost:9090");
            Console.WriteLine();

            // The SecurityPublisher simulates a bulk market data feed —
            // the kind used by trading desks to receive real-time price updates
            // for equities, FX, and fixed income instruments.
            var publisher = new SecurityPublisher();

            using (var cts = new CancellationTokenSource())
            {
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    Console.WriteLine("\n[INFO] Shutting down...");
                    cts.Cancel();
                };

                Console.WriteLine("[INFO] Publishing market data... (Ctrl+C to stop)");
                Console.WriteLine();

                publisher.Run(cts.Token);
            }

            metricsServer.Stop();
            Console.WriteLine("[INFO] Stopped.");
        }
    }
}
