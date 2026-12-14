using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Tv
{
    /// <summary>
    /// Helpers for International Standard Serial Numbers (ISSN).
    /// </summary>
    public static class Issn
    {
        /// <summary>
        /// Normalise to the canonical "NNNN-NNNX" form (hyphenated, upper-case check
        /// digit). Returns null for empty input and the trimmed upper-cased value if
        /// it isn't a plausible 8-character ISSN.
        /// </summary>
        public static string Normalize(string issn)
        {
            if (issn.IsNullOrWhiteSpace())
            {
                return null;
            }

            var cleaned = issn.Replace("-", string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();

            if (cleaned.Length == 8)
            {
                return cleaned.Insert(4, "-");
            }

            return cleaned;
        }

        /// <summary>
        /// Validate the ISSN check digit (mod 11, 'X' = 10).
        /// </summary>
        public static bool IsValid(string issn)
        {
            var cleaned = Normalize(issn);

            if (cleaned.IsNullOrWhiteSpace() || cleaned.Length != 9 || cleaned[4] != '-')
            {
                return false;
            }

            var digits = cleaned.Replace("-", string.Empty);
            var sum = 0;

            for (var i = 0; i < 7; i++)
            {
                if (!char.IsDigit(digits[i]))
                {
                    return false;
                }

                sum += (8 - i) * (digits[i] - '0');
            }

            var checkChar = digits[7];
            var check = checkChar == 'X' ? 10 : char.IsDigit(checkChar) ? checkChar - '0' : -1;

            if (check < 0)
            {
                return false;
            }

            return (sum + check) % 11 == 0;
        }
    }
}
