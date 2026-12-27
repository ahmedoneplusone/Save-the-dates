using System.Globalization;
using System.Text;

namespace Alhaq.Core
{
    /// <summary>
    /// How the unlock page writes the store's price. Riyals are written the way the game writes every number,
    /// 9.99 SAR as «٩٫٩٩ ر.س»: the stores spell them differently from phone to phone, and the new riyal sign is not in
    /// the game's font. A player whose store account is in another country sees that store's own text.
    /// </summary>
    public static class PriceText
    {
        const char Zero = '٠';
        const char Point = '٫';

        /// <summary>price, its currency code and the store's text for it; null when the store gave nothing to show.</summary>
        public static string For(decimal price, string currency, string storeText)
        {
            if (currency != "SAR" || price <= 0m) return string.IsNullOrWhiteSpace(storeText) ? null : storeText;
            string s = price.ToString(price == decimal.Truncate(price) ? "0" : "0.00", CultureInfo.InvariantCulture);
            var sb = new StringBuilder(s.Length + 4);
            foreach (char c in s) sb.Append(c == '.' ? Point : (char)(Zero + (c - '0')));
            return sb.Append(" ر.س").ToString();
        }
    }
}
