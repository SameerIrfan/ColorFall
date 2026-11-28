using System;
using System.Collections.Generic;

namespace Colorfall.Services
{
    public enum ProductKind { Consumable, NonConsumable }

    public sealed class ProductDef
    {
        public string Id;
        public ProductKind Kind;
        public string Title;
        public string Description;
        public string FallbackPrice;
        public int Coins;
        public int Hints;
        public bool RemovesAds;
        public int PassDays;      // Flow Pass: days added on purchase
        public string Badge;
    }

    /// <summary>The IAP catalogue (workflow §4). Product ids must match the Play Console.</summary>
    public static class Catalog
    {
        public const string RemoveAds = "remove_ads";
        public const string StarterPack = "starter_pack";
        public const string CoinsSmall = "coins_small";
        public const string CoinsMedium = "coins_medium";
        public const string CoinsLarge = "coins_large";
        public const string FlowPass = "flow_pass";

        public static readonly ProductDef[] Products =
        {
            new ProductDef { Id = FlowPass, Kind = ProductKind.Consumable, Title = "Flow Pass", Description = "30 days: 500 coins now, 100 coins + 1 hint every day, no ads between levels, an extra daily spin", FallbackPrice = "$4.99", Coins = 500, PassDays = 30, Badge = "30 DAYS" },
            new ProductDef { Id = StarterPack, Kind = ProductKind.NonConsumable, Title = "Starter Pack", Description = "No more interstitial ads, 1,000 coins and 10 hints", FallbackPrice = "$4.99", Coins = 1000, Hints = 10, RemovesAds = true, Badge = "BEST VALUE" },
            new ProductDef { Id = RemoveAds, Kind = ProductKind.NonConsumable, Title = "Remove Ads", Description = "No interstitial ads between levels. Optional reward videos stay available.", FallbackPrice = "$2.99", RemovesAds = true },
            new ProductDef { Id = CoinsSmall, Kind = ProductKind.Consumable, Title = "Pouch of Coins", Description = "500 coins", FallbackPrice = "$0.99", Coins = 500 },
            new ProductDef { Id = CoinsMedium, Kind = ProductKind.Consumable, Title = "Chest of Coins", Description = "1,800 coins", FallbackPrice = "$2.99", Coins = 1800, Badge = "+20%" },
            new ProductDef { Id = CoinsLarge, Kind = ProductKind.Consumable, Title = "Vault of Coins", Description = "5,000 coins", FallbackPrice = "$6.99", Coins = 5000, Badge = "+40%" },
        };

        public static ProductDef Find(string id)
        {
            foreach (var p in Products) if (p.Id == id) return p;
            return null;
        }
    }

    public enum PurchaseResult { Success, Cancelled, Failed, Pending, Unavailable }

    public interface IStoreService
    {
        bool IsReady { get; }
        void Initialize(Action done);
        string PriceOf(string productId);
        void Purchase(string productId, Action<PurchaseResult> done);
        void Restore(Action<bool> done);
        event Action Changed;
    }

    /// <summary>Grants purchased content. Shared by every store implementation so rewards are identical.</summary>
    public sealed class Entitlements
    {
        readonly SaveService save;
        readonly EconomyService economy;
        public event Action Changed;

        public Entitlements(SaveService save, EconomyService economy) { this.save = save; this.economy = economy; }

        /// <summary>Set by the App: adds Flow Pass days (kept out of this class so purchases stay in one place).</summary>
        public Action<int> ExtendPass;

        public bool Owns(string id) => save.Data.ownedProducts.Contains(id);

        public void Grant(string id)
        {
            var p = Catalog.Find(id);
            if (p == null) return;
            if (p.Kind == ProductKind.NonConsumable)
            {
                if (Owns(id)) { ApplyFlags(p); return; } // restore: don't double-grant coins
                save.Data.ownedProducts.Add(id);
            }
            ApplyFlags(p);
            if (p.PassDays > 0) ExtendPass?.Invoke(p.PassDays);
            if (p.Coins > 0) economy.AddCoins(p.Coins, "iap_" + id);
            if (p.Hints > 0) economy.AddHints(p.Hints, "iap_" + id);
            save.Save();
            Changed?.Invoke();
        }

        void ApplyFlags(ProductDef p)
        {
            if (p.RemovesAds && !save.Data.removeAds) { save.Data.removeAds = true; save.Save(); Changed?.Invoke(); }
        }
    }

    /// <summary>Editor / development stand-in: purchases succeed instantly so flows can be tested.</summary>
    public sealed class FakeStoreService : IStoreService
    {
        readonly Entitlements ent;
        public event Action Changed;
        public bool IsReady => true;
        public FakeStoreService(Entitlements ent) { this.ent = ent; }
        public void Initialize(Action done) { done?.Invoke(); Changed?.Invoke(); }
        public string PriceOf(string id) => Catalog.Find(id)?.FallbackPrice ?? "";
        public void Purchase(string id, Action<PurchaseResult> done)
        {
            ent.Grant(id);
            done?.Invoke(PurchaseResult.Success);
            Changed?.Invoke();
        }
        public void Restore(Action<bool> done) { done?.Invoke(true); }
    }

    /// <summary>Used in release builds when no billing backend is available (e.g. sideloaded APK).</summary>
    public sealed class UnavailableStoreService : IStoreService
    {
        public event Action Changed { add { } remove { } }
        public bool IsReady => false;
        public void Initialize(Action done) => done?.Invoke();
        public string PriceOf(string id) => Catalog.Find(id)?.FallbackPrice ?? "";
        public void Purchase(string id, Action<PurchaseResult> done) => done?.Invoke(PurchaseResult.Unavailable);
        public void Restore(Action<bool> done) => done?.Invoke(false);
    }
}
