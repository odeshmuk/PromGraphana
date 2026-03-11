namespace PromGraphana.Market
{
    /// <summary>
    /// Represents a single security's market data snapshot.
    ///
    /// In a real investment bank, this would arrive via a low-latency market data
    /// feed (e.g., Bloomberg B-PIPE, Refinitiv TREP, or an internal aggregator).
    /// Each update contains the current best bid/ask prices and the last traded price.
    /// </summary>
    public class MarketData
    {
        /// <summary>Ticker symbol, e.g. "AAPL US Equity", "EUR/USD", "UST 4.5% 2034".</summary>
        public string Ticker { get; set; }

        /// <summary>Asset class for grouping in dashboards: Equity, FX, FixedIncome.</summary>
        public string AssetClass { get; set; }

        /// <summary>Best bid price (the highest price a buyer will pay).</summary>
        public double Bid { get; set; }

        /// <summary>Best ask/offer price (the lowest price a seller will accept).</summary>
        public double Ask { get; set; }

        /// <summary>Last traded price.</summary>
        public double LastPrice { get; set; }

        /// <summary>
        /// Bid-ask spread, a key liquidity indicator.
        /// Tight spreads indicate a liquid market; wide spreads indicate illiquidity or stress.
        /// </summary>
        public double Spread => Ask - Bid;

        /// <summary>Volume of shares/units traded in the current session.</summary>
        public long Volume { get; set; }

        /// <summary>How many price updates have been published for this security.</summary>
        public long UpdateCount { get; set; }
    }
}
