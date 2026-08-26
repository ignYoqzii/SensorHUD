namespace SensorHUD.Core.Metrics;

public static partial class MetricRegistry
{
    public const string Clock = "clock";

    private static MetricDefinition[] CreateDateTimeDefinitions() =>
        [
        new()
        {
            Id = Clock,
            Category = MetricCategory.DateTime,
            Name = "Clock",
            Unit = string.Empty,
            Format = "h'h'mm tt",
            Decimals = 0,
            TextColor = "#FFFFFFFF",
            ValueUnitColor = "#FFFFFFFF",
            IsVisibleByDefault = true,
            SortOrder = 0,
            ValueKind = MetricValueKind.UnixTimeMilliseconds,
        },
        ];
}
