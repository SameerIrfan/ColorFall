#if COLORFALL_IAP
using System;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace Colorfall.Services
{
    /// <summary>
    /// Google Play Billing through Unity IAP (workflow P6.5). Purchases are granted through <see cref="Entitlements"/>
    /// so the fake and real stores reward identically. Non-consumables are restored automatically on start-up.
    /// </summary>
    public sealed class UnityIapStoreService : IStoreService, IDetailedStoreListener
    {
        readonly Entitlements ent;
        IStoreController controller;
        IExtensionProvider extensions;
        Action<PurchaseResult> pending;
        Action initDone;
        bool initFinished;

        public event Action Changed;

        public UnityIapStoreService(Entitlements ent) { this.ent = ent; }

        public bool IsReady => controller != null;

        public async void Initialize(Action done)
        {
            initDone = done;
            try
            {
                await UnityServices.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IAP] Unity Services init: " + e.Message);
            }
            try
            {
                var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                foreach (var p in Catalog.Products)
                    builder.AddProduct(p.Id, p.Kind == ProductKind.Consumable ? ProductType.Consumable : ProductType.NonConsumable);
                UnityPurchasing.Initialize(this, builder);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IAP] Init failed: " + e.Message);
                FinishInit();
            }
            Tween.Delayed(8f, FinishInit); // never block start-up on billing
        }

        void FinishInit()
        {
            if (initFinished) return;
            initFinished = true;
            initDone?.Invoke();
        }

        public void OnInitialized(IStoreController c, IExtensionProvider e)
        {
            controller = c;
            extensions = e;
            // Restore owned non-consumables (Google returns them with receipts on start-up)
            foreach (var p in c.products.all)
                if (p.hasReceipt && p.definition.type == ProductType.NonConsumable) ent.Grant(p.definition.id);
            Changed?.Invoke();
            FinishInit();
        }

        public void OnInitializeFailed(InitializationFailureReason error) => OnInitializeFailed(error, null);

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogWarning("[IAP] Initialize failed: " + error + " " + message);
            FinishInit();
        }

        public string PriceOf(string productId)
        {
            var p = controller?.products.WithID(productId);
            if (p != null && p.availableToPurchase && !string.IsNullOrEmpty(p.metadata.localizedPriceString)) return p.metadata.localizedPriceString;
            return Catalog.Find(productId)?.FallbackPrice ?? "";
        }

        public void Purchase(string productId, Action<PurchaseResult> done)
        {
            if (controller == null) { done?.Invoke(PurchaseResult.Unavailable); return; }
            var p = controller.products.WithID(productId);
            if (p == null || !p.availableToPurchase) { done?.Invoke(PurchaseResult.Unavailable); return; }
            pending = done;
            controller.InitiatePurchase(p);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            ent.Grant(args.purchasedProduct.definition.id);
            var cb = pending;
            pending = null;
            cb?.Invoke(PurchaseResult.Success);
            Changed?.Invoke();
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failure)
        {
            var cb = pending;
            pending = null;
            cb?.Invoke(failure.reason == PurchaseFailureReason.UserCancelled ? PurchaseResult.Cancelled : PurchaseResult.Failed);
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            var cb = pending;
            pending = null;
            cb?.Invoke(reason == PurchaseFailureReason.UserCancelled ? PurchaseResult.Cancelled : PurchaseResult.Failed);
        }

        public void Restore(Action<bool> done)
        {
            if (extensions == null) { done?.Invoke(false); return; }
            var google = extensions.GetExtension<IGooglePlayStoreExtensions>();
            google.RestoreTransactions((ok, msg) =>
            {
                Changed?.Invoke();
                done?.Invoke(ok);
            });
        }
    }
}
#endif
