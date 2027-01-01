// Adapted from Serilog.Extensions.Hosting 11.0.1.
using Serilog.Core;
using Serilog.Events;

namespace Serilog.Extensions.Hosting;

/// <summary>
/// A no-op enricher used to create an <see cref="ILogger"/> from a Serilog
/// logger that does not dispose the underlying pipeline when disposed.
/// </summary>
internal sealed class NullEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
    }
}
