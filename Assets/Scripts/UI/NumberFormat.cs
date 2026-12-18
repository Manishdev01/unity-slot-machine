using System.Globalization;

namespace SlotGame.UI
{
    public static class NumberFormat
    {
        /// <summary>1234567 -> "1,234,567" regardless of the player's locale.</summary>
        public static string Credits(int value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
