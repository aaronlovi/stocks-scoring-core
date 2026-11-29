using System;
using System.Collections.Generic;

namespace InnoAndLogic.Scoring.Rules.Math;

/// <summary>Arithmetic on <see cref="decimal"/> that the framework doesn't provide.</summary>
public static class DecimalMath {
    /// <summary>
    /// The middle value of <paramref name="values"/>, or the mean of the two middle values for an even count.
    /// Sorts a copy (insertion sort: the lists are a handful of years), so the input keeps its order.
    /// </summary>
    public static decimal Median(IReadOnlyList<decimal> values) {
        if (values.Count == 0)
            throw new ArgumentException("The median of no values is undefined.", nameof(values));

        decimal[] sorted = new decimal[values.Count];
        for (int i = 0; i < values.Count; i++) {
            decimal value = values[i];
            int position = i;
            while (position > 0 && sorted[position - 1] > value) {
                sorted[position] = sorted[position - 1];
                position--;
            }
            sorted[position] = value;
        }

        int middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }

    /// <summary><paramref name="sum"/> ÷ <paramref name="count"/>, unrounded; null when the count is 0 (no values to average).</summary>
    public static decimal? MeanOrNull(decimal sum, int count) {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), count, "A count can't be negative.");
        return count == 0 ? null : sum / count;
    }
}
