using System;
using System.Collections.Generic;
using System.Globalization;
using SensorHUD.Core.Settings;

namespace SensorHUD.Core.Metrics;

/// <summary>
/// Identifies the semantic role of a metric-format segment.
/// </summary>
public enum MetricTextRole
{
    Text,
    Value,
    Unit,
}

/// <summary>
/// One formatted segment of a metric format.
/// </summary>
public readonly record struct MetricTextPart(
    string Text,
    MetricTextRole Role);

/// <summary>
/// Formats raw registry values into typed text parts for the frontend.
/// </summary>
public static class MetricFormatter
{
    private static readonly FormatToken[] NumericTokens =
    [
        new("{value}", MetricTextRole.Value),
        new("{unit}", MetricTextRole.Unit),
        new("{name}", MetricTextRole.Text),
        new("{device}", MetricTextRole.Text),
    ];
    private static readonly string[] NumericFormats = ["F0", "F1", "F2"];

    /// <summary>
    /// Formats one presentation slot. Missing values become frontend-only
    /// placeholders and are never serialized as telemetry.
    /// </summary>
    public static IReadOnlyList<MetricTextPart> Format(
        MetricDefinition definition,
        double? value,
        string? deviceName,
        MetricOverrides? overrides)
    {
        ArgumentNullException.ThrowIfNull(definition);

        string format = string.IsNullOrWhiteSpace(overrides?.Format)
            ? definition.Format
            : overrides.Format;
        return definition.ValueKind == MetricValueKind.UnixTimeMilliseconds
            ? FormatTimestamp(definition, value, format)
            : FormatNumber(definition, value, deviceName, overrides, format);
    }

    private static MetricTextPart[] FormatTimestamp(
        MetricDefinition definition,
        double? value,
        string format)
    {
        if (value is not double available)
        {
            return [new MetricTextPart("N/A", MetricTextRole.Value)];
        }

        DateTimeOffset localTime;
        try
        {
            long unixMilliseconds = checked((long)available);
            localTime = DateTimeOffset
                .FromUnixTimeMilliseconds(unixMilliseconds)
                .ToLocalTime();
        }
        catch (OverflowException)
        {
            return [new MetricTextPart("N/A", MetricTextRole.Value)];
        }
        catch (ArgumentOutOfRangeException)
        {
            return [new MetricTextPart("N/A", MetricTextRole.Value)];
        }

        string text;
        try
        {
            text = localTime.ToString(format, CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            text = localTime.ToString(
                definition.Format,
                CultureInfo.InvariantCulture);
        }

        return [new MetricTextPart(text, MetricTextRole.Value)];
    }

    private static List<MetricTextPart> FormatNumber(
        MetricDefinition definition,
        double? value,
        string? deviceName,
        MetricOverrides? overrides,
        string format)
    {
        int decimals = overrides?.Decimals ?? definition.Decimals;
        string numericValue = value is double available
            ? available.ToString(
                GetNumericFormat(decimals),
                CultureInfo.CurrentCulture)
            : "N/A";
        string resolvedDeviceName = string.IsNullOrWhiteSpace(deviceName)
            ? MetricRegistry.GetCategory(definition.Category).Name
            : deviceName;

        List<MetricTextPart> parts = new(4);
        int position = 0;
        while (position < format.Length)
        {
            FormatToken? next = null;
            int nextIndex = format.Length;
            foreach (FormatToken token in NumericTokens)
            {
                int index = format.IndexOf(
                    token.Text,
                    position,
                    StringComparison.Ordinal);
                if (index >= 0 && index < nextIndex)
                {
                    next = token;
                    nextIndex = index;
                }
            }

            if (next is null)
            {
                Add(parts, format[position..], MetricTextRole.Text);
                break;
            }

            Add(parts, format[position..nextIndex], MetricTextRole.Text);
            Add(
                parts,
                Replace(
                    next.Text,
                    definition,
                    numericValue,
                    resolvedDeviceName),
                next.Role);
            position = nextIndex + next.Text.Length;
        }

        return parts;
    }

    private static string Replace(
        string token,
        MetricDefinition definition,
        string value,
        string deviceName) => token switch
        {
            "{value}" => value,
            "{unit}" => definition.Unit,
            "{name}" => definition.Name,
            "{device}" => deviceName,
            _ => token,
        };

    private static string GetNumericFormat(int decimals) =>
        (uint)decimals < NumericFormats.Length
            ? NumericFormats[decimals]
            : $"F{decimals}";

    private static void Add(
        List<MetricTextPart> parts,
        string text,
        MetricTextRole role)
    {
        if (text.Length > 0)
        {
            parts.Add(new MetricTextPart(text, role));
        }
    }

    private sealed record FormatToken(string Text, MetricTextRole Role);
}
