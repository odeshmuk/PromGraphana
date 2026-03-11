using System;
using Prometheus;

namespace PromGraphana.Infrastructure
{
    /// <summary>
    /// Hosts a lightweight HTTP endpoint that Prometheus scrapes to collect metrics.
    ///
    /// How Prometheus scraping works:
    ///   1. This app exposes GET http://localhost:{port}/metrics
    ///   2. Prometheus is configured (in prometheus.yml) to scrape this URL every N seconds
    ///   3. Each scrape returns the current metric values in the Prometheus text format
    ///   4. Prometheus stores these as time series in its TSDB (time-series database)
    ///   5. Grafana queries Prometheus via PromQL to render dashboards
    ///
    /// prometheus-net's MetricServer uses HttpListener under the hood,
    /// which works on .NET Framework 4.8 without requiring IIS or ASP.NET.
    ///
    /// Note: On Windows you may need to run as Administrator or run:
    ///   netsh http add urlacl url=http://+:9091/metrics/ user=DOMAIN\username
    /// to allow the HttpListener to bind to the port.
    /// </summary>
    public class MetricsServer
    {
        private readonly int _port;
        private IMetricServer _server;

        public MetricsServer(int port)
        {
            _port = port;
        }

        public void Start()
        {
            try
            {
                // MetricServer from prometheus-net starts an HttpListener
                // on /metrics at the specified port.
                _server = new Prometheus.MetricServer(port: _port);
                _server.Start();
                Console.WriteLine($"[INFO] Metrics server started on port {_port}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WARN] Could not start metrics server: {ex.Message}");
                Console.WriteLine("[WARN] You may need to run as Administrator or configure urlacl.");
                Console.WriteLine($"[HINT] Run: netsh http add urlacl url=http://+:{_port}/metrics/ user=%USERNAME%");
            }
        }

        public void Stop()
        {
            _server?.StopAsync().GetAwaiter().GetResult();
        }
    }
}
