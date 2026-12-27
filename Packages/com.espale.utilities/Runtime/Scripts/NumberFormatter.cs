using System;
using System.Globalization;

namespace Espale.Utilities
{
    /// <summary>
    /// Shortens big numbers for the UI, such as 999, 1.2K, 45.6K, 123K and 4.5M. The result is the same on every system
    /// language, and it's cut instead of rounded, so a number never looks bigger than it is.
    /// </summary>
    public static class NumberFormatter
    {
        // Each suffix is a thousand times the one before it.
        private static readonly string[] suffixes =
        {
            "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc",
        };

        // Makes up for values such as 0.29 * 100 ending up just below 29.
        private const double CUT_TOLERANCE = 1e-9;

        /// <summary>
        /// Formats the number with one decimal below 100 of its suffix (1.2K, 45.6K) and none above (123K). Numbers past the
        /// last suffix use scientific notation (1.5e+36).
        /// </summary>
        /// <param name="value">Number to format.</param>
        /// <param name="smallDecimals">Most decimals to keep below 1000. Useful for rates, where 6.5 shouldn't become 6.</param>
        public static string Format(double value, int smallDecimals = 0)
        {
            if (double.IsNaN(value)) return "0";
            if (double.IsPositiveInfinity(value)) return "inf";
            if (double.IsNegativeInfinity(value)) return "-inf";
            if (value < 0d)
            {
                var positive = Format(-value, smallDecimals);
                return positive == "0" ? positive : "-" + positive;
            }

            if (value < 1000d) return Cut(value, Math.Max(0, smallDecimals));

            var group = (int) Math.Floor(Math.Log10(value) / 3d);
            var scaled = value / Math.Pow(1000d, group);

            // Log10 and Pow can be off by a tiny amount around the powers of 1000, so check the group with the value itself.
            while (scaled >= 1000d) { group++; scaled /= 1000d; }
            while (scaled < 1d) { group--; scaled *= 1000d; }

            if (group >= suffixes.Length) return value.ToString("0.##e+0", CultureInfo.InvariantCulture);
            return Cut(scaled, scaled < 100d ? 1 : 0) + suffixes[group];
        }

        /// <summary>
        /// Same as <see cref="Format"/>, but positive numbers start with a plus sign (+12.5). Zero has no sign.
        /// </summary>
        /// <param name="value">Number to format.</param>
        /// <param name="smallDecimals">Most decimals to keep below 1000.</param>
        public static string FormatSigned(double value, int smallDecimals = 1)
        {
            var text = Format(value, smallDecimals);
            return value > 0d && text != "0" ? "+" + text : text;
        }

        private static string Cut(double value, int decimals)
        {
            var factor = Math.Pow(10d, decimals);
            // The tolerance must not carry a value over to the next group (999.9999999999 -> 1000).
            var cut = Math.Min(Math.Floor(value * factor + CUT_TOLERANCE), 1000d * factor - 1d) / factor;
            return cut.ToString(decimals > 0 ? "0." + new string('#', decimals) : "0", CultureInfo.InvariantCulture);
        }
    }
}
