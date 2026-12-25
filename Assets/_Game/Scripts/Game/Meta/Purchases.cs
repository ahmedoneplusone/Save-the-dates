using System;

namespace Alhaq.Game.Meta
{
    /// <summary>
    /// The one door to real-money purchases. Nothing is sold yet: there are no store accounts, so <see cref="Available"/>
    /// is false and the unlock page shows «قريبًا». To switch it on later: add Unity IAP, create the product
    /// <see cref="UnlockAllId"/> (non-consumable) in App Store Connect and Google Play Console, then fill in the four
    /// members below. The page (Cards.UnlockAll), the saved flag (Profile.allLevels) and the rule that opens the levels
    /// (Progress.IsOpen) are already in place and need no change.
    /// </summary>
    public static class Purchases
    {
        public const string UnlockAllId = "unlock_all_levels";

        /// <summary>True once the store is connected and its products are loaded.</summary>
        public static bool Available => false;

        /// <summary>
        /// While the store is not connected the unlock page's button opens the levels at no charge, so testers can play
        /// past chapter 1. Set this to false (or connect the store) before a public release.
        /// </summary>
        public const bool FreeUntilTheStoreOpens = true;

        /// <summary>The store's own price text for a product («١٩٫٩٩ ر.س»), or null while the store is not connected.</summary>
        public static string Price(string productId) => null;

        /// <summary>Start a purchase; calls back with true when the store confirms it.</summary>
        public static void Buy(string productId, Action<bool> done) => done?.Invoke(false);

        /// <summary>Give back what this account already bought (Apple requires the button); true when something was restored.</summary>
        public static void Restore(Action<bool> done) => done?.Invoke(false);
    }
}
