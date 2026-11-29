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

    /// <summary>The largest root degree <see cref="NthRoot"/> accepts: 2^64 still fits in a decimal.</summary>
    public const int MaxRootDegree = 64;

    private const decimal RootTolerance = 1e-20m;
    private const int MaxRootIterations = 100;

    /// <summary>
    /// The <paramref name="n"/>th root of <paramref name="x"/> in decimal only (LLD 9, as amended in C8), for F-13's growth.
    /// x is written as 2^(k·n) × m with m in [1, 2^n), so the root is 2^k × the root of m, which lies in [1, 2).
    /// Newton's iteration y ← ((n − 1)·y + m ÷ y^(n−1)) ÷ n starts at 2, above that root, so every step stays in
    /// [root, 2] and y^(n−1) can't overflow; it stops when a step moves less than 1e-20, or after 100 steps.
    /// </summary>
    public static decimal NthRoot(decimal x, int n) {
        if (x <= 0m)
            throw new ArgumentOutOfRangeException(nameof(x), x, "The root is defined here only for x > 0.");
        if (n < 1 || n > MaxRootDegree)
            throw new ArgumentOutOfRangeException(nameof(n), n, $"The root degree must be between 1 and {MaxRootDegree}.");
        if (n == 1)
            return x;

        decimal reductionBase = PowerOfTwo(n);
        decimal mantissa = x;
        int exponent = 0;
        while (mantissa >= reductionBase) {
            mantissa /= reductionBase;
            exponent++;
        }
        while (mantissa < 1m) {
            mantissa *= reductionBase;
            exponent--;
        }

        decimal root = 2m;
        for (int iteration = 0; iteration < MaxRootIterations; iteration++) {
            decimal next = ((n - 1) * root + mantissa / Power(root, n - 1)) / n;
            bool converged = decimal.Abs(next - root) <= RootTolerance;
            root = next;
            if (converged)
                break;
        }

        decimal scale = PowerOfTwo(int.Abs(exponent));
        return exponent >= 0 ? root * scale : root / scale;
    }

    private static decimal PowerOfTwo(int exponent) => Power(2m, exponent);

    /// <summary><paramref name="value"/> to a non-negative whole power, by repeated multiplication.</summary>
    private static decimal Power(decimal value, int exponent) {
        decimal result = 1m;
        for (int i = 0; i < exponent; i++)
            result *= value;
        return result;
    }
}
