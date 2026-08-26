using SensorHUD.Core.Metrics;
using SensorHUD.Core.Telemetry;

namespace SensorHUD.Collector.Sampling.SystemClock;

/// <summary>
/// Publishes the current instant as Unix milliseconds. The widget applies the
/// user's local time zone and selected date/time format.
/// </summary>
internal sealed class SystemClockMetricProvider : IMetricProvider
{
    private static readonly ProvidedMetricDefinition[] Outputs =
    [
        ProvidedMetricDefinition.Global(MetricRegistry.Clock),
    ];

    public IReadOnlyList<ProvidedMetricDefinition> Metrics => Outputs;

    public void Sample(IMetricSampleSink sink) => sink.PublishGlobal(
        MetricRegistry.Clock,
        DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
}
