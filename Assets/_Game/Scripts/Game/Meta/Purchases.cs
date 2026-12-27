using System;
using System.Collections.Generic;
using System.Linq;
using Alhaq.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Alhaq.Game.Meta
{
    /// <summary>What came of a tap on the price or on «استرجاع الشراء».</summary>
    public enum StoreAnswer
    {
        /// <summary>The player owns the full game, and it is open.</summary>
        Owned,
        /// <summary>He closed the store's sheet himself: nothing to say.</summary>
        Cancelled,
        /// <summary>A parent has to approve it, or the payment is on its way: it opens by itself when that is done.</summary>
        Waiting,
        /// <summary>Restore: this store account never bought it.</summary>
        NothingToRestore,
        Failed,
    }

    /// <summary>
    /// The one door to real-money purchases: Unity IAP over the App Store and Google Play. One product is sold,
    /// <see cref="UnlockAllId"/>, bought once and kept for ever (non-consumable). It has to exist under that id in App Store
    /// Connect and in Google Play Console; its price is set there and shown here as the store gives it. Until it does, or
    /// with no internet, <see cref="Available"/> is false. In the Editor Unity's pretend store answers instead.
    ///
    /// The game is opened and saved first and the purchase closed after (OnPending): a purchase that was paid but not saved
    /// is handed over again the next time the game starts, so nobody pays and gets nothing. The same path brings a purchase
    /// back on a new phone, and opens the game when a parent approves later.
    /// </summary>
    public static class Purchases
    {
        public const string UnlockAllId = "unlock_all_levels";

        /// <summary>
        /// While the store is not connected the unlock page's button opens the levels at no charge, so testers can play
        /// past chapter 1. It MUST be false in the version that goes to the stores: left on, a player with no internet gets
        /// the game for nothing.
        /// </summary>
        public static readonly bool FreeUntilTheStoreOpens = true;

        const float AskAgainAfter = 15f;     // seconds before the store is asked again for a product it has not given

        static StoreController _store;
        static Func<bool> _owned, _open;
        static Action<StoreAnswer> _buying, _restoring;
        static float _askedAt = float.NegativeInfinity;

        /// <summary>The price arrived, or the game was opened: the unlock page draws itself again.</summary>
        public static event Action Changed;

        // play mode in the Editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _store = null;
            _owned = _open = null;
            _buying = _restoring = null;
            _askedAt = float.NegativeInfinity;
            Changed = null;
        }

        static Product Find(string productId) => _store?.GetProducts().FirstOrDefault(x => x.definition.id == productId);

        /// <summary>True once the store is connected and has given the product and its price.</summary>
        public static bool Available => Find(UnlockAllId) != null;

        /// <summary>The store's price for a product («٩٫٩٩ ر.س»), or null while the store has not given it.</summary>
        public static string Price(string productId)
        {
            var m = Find(productId)?.metadata;
            return m == null ? null : PriceText.For(m.localizedPrice, m.isoCurrencyCode, m.localizedPriceString);
        }

        /// <summary>
        /// Once, when the game starts. owned: does the save already have the full game? open: open it and save it, and say
        /// whether the save was written.
        /// </summary>
        public static void Start(Func<bool> owned, Func<bool> open)
        {
            if (_store != null) return;
            _owned = owned;
            _open = open;
            try
            {
                _store = UnityIAPServices.StoreController();
                // all of them before Connect: a purchase left open last time can arrive the moment the store answers
                _store.OnStoreDisconnected += why => Debug.Log("[Alhaq] store not connected: " + why.Message);
                _store.OnProductsFetched += _ => { Changed?.Invoke(); _store.FetchPurchases(); };
                _store.OnProductsFetchFailed += why => Debug.Log("[Alhaq] the store did not give the product: " + why.FailureReason);
                _store.OnPurchasesFetched += OnFetched;
                _store.OnPurchasesFetchFailed += why =>
                {
                    Debug.Log("[Alhaq] purchases not read: " + why.Message);
                    Restored(StoreAnswer.Failed);
                };
                _store.OnPurchasePending += OnPending;
                _store.OnPurchaseConfirmed += order =>
                {
                    // not closed at the store: the game is open all the same, and the store hands it over again next time
                    if (order is FailedOrder failed) Debug.LogWarning("[Alhaq] purchase not closed: " + failed.FailureReason + " " + failed.Details);
                };
                _store.OnPurchaseFailed += OnFailed;
                _store.OnPurchaseDeferred += _ => Bought(StoreAnswer.Waiting);
            }
            catch (Exception e)
            {
                _store = null;
                Debug.LogWarning("[Alhaq] store off: " + e.Message);
                return;
            }
            Refresh();
        }

        /// <summary>Ask the store again if it has not answered yet: when the unlock page opens and when the game comes back to the front.</summary>
        public static async void Refresh()
        {
            if (_store == null || Available || Time.realtimeSinceStartup - _askedAt < AskAgainAfter) return;
            _askedAt = Time.realtimeSinceStartup;
            try
            {
                if (_store.GetConnectionState() != ConnectionState.Connected) await _store.Connect();
                if (_store.GetConnectionState() != ConnectionState.Connected) return;
                _store.FetchProductsWithNoRetries(new List<ProductDefinition> { new ProductDefinition(UnlockAllId, ProductType.NonConsumable) });
            }
            catch (Exception e) { Debug.Log("[Alhaq] store not reached: " + e.Message); }
        }

        /// <summary>Open the store's own payment sheet for a product.</summary>
        public static void Buy(string productId, Action<StoreAnswer> done)
        {
            var product = Find(productId);
            if (product == null) { Refresh(); done?.Invoke(StoreAnswer.Failed); return; }
            _buying = done;
            _store.PurchaseProduct(product);
        }

        /// <summary>Give back what this store account already bought (Apple requires the button).</summary>
        public static void Restore(Action<StoreAnswer> done)
        {
            if (!Available) { Refresh(); done?.Invoke(StoreAnswer.Failed); return; }
            _restoring = done;
            if (Application.isEditor) { _store.FetchPurchases(); return; }      // the pretend store has no restore: read what it sold
            // the answer only says that the store was asked; what this account owns comes with the purchases (OnFetched)
            _store.RestoreTransactions((asked, error) =>
            {
                if (asked) { _store.FetchPurchases(); return; }
                Debug.Log("[Alhaq] restore failed: " + error);
                Restored(StoreAnswer.Failed);
            });
        }

        static bool IsFullGame(Order order) => order.CartOrdered.Items().Any(x => x.Product.definition.id == UnlockAllId);

        /// <summary>Paid: open the game, save it, and only then close the purchase at the store.</summary>
        static void OnPending(PendingOrder order)
        {
            if (!IsFullGame(order)) return;
            if (_open()) _store.ConfirmPurchase(order);
            Bought(StoreAnswer.Owned);
            Changed?.Invoke();
        }

        /// <summary>What this account owns, read at every start and on a restore. Nothing is ever taken away here: offline the list can be empty.</summary>
        static void OnFetched(Orders orders)
        {
            if (!_owned() && orders.ConfirmedOrders.Any(IsFullGame))
            {
                _open();
                Changed?.Invoke();
            }
            Restored(_owned() ? StoreAnswer.Owned : StoreAnswer.NothingToRestore);
        }

        static void OnFailed(FailedOrder order)
        {
            switch (order.FailureReason)
            {
                case PurchaseFailureReason.UserCancelled:
                case PurchaseFailureReason.OrderCancelled:
                    Bought(StoreAnswer.Cancelled);
                    break;
                case PurchaseFailureReason.ExistingPurchasePending:
                    Bought(StoreAnswer.Waiting);
                    break;
                case PurchaseFailureReason.DuplicateTransaction:
                    // this account already owns it (bought on another phone): read its purchases instead of charging again
                    var done = _buying;
                    _buying = null;
                    _restoring = answer => done?.Invoke(answer == StoreAnswer.Owned ? answer : StoreAnswer.Failed);
                    _store.FetchPurchases();
                    break;
                default:
                    Debug.Log("[Alhaq] purchase failed: " + order.FailureReason + " " + order.Details);
                    Bought(StoreAnswer.Failed);
                    break;
            }
        }

        static void Bought(StoreAnswer answer) { var f = _buying; _buying = null; f?.Invoke(answer); }
        static void Restored(StoreAnswer answer) { var f = _restoring; _restoring = null; f?.Invoke(answer); }
    }
}
