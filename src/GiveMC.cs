using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

// false = not vanilla compatible: the MC Giver is a new item, so everyone in the lobby needs the mod.
[ContentWarningPlugin(ModInfo.Owner + "." + ModInfo.Name, ModInfo.Version, false)]
public class GiveMC
{
    static readonly Guid ItemGuid = new Guid("4c9b7e12-83d5-4f6a-b0e9-51d2a7c83f64");

    public static int Price = 0;
    public static Item Item;
    static GiverManager manager;

    static GiveMC()
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(typeof(GiveMC).Assembly.Location), "config.txt");
            if (File.Exists(path))
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] kv = line.Split('=');
                    int i;
                    if (kv.Length == 2 && kv[0].Trim() == "Price" && int.TryParse(kv[1].Trim(), out i) && i >= 0) Price = i;
                }
        }
        catch (Exception e) { Debug.LogException(e); }
        Debug.Log("[GiveMC] Loaded: the MC Giver costs $" + Price);
    }

    // Adds the gadget to the game's item list. It starts as a copy of an existing one; GiverView gives it its own model.
    public static void Register()
    {
        try
        {
            if (manager == null)
            {
                GameObject o = new GameObject("GiverManager");
                UnityEngine.Object.DontDestroyOnLoad(o);
                manager = o.AddComponent<GiverManager>();
            }
            ItemDatabase db = ItemDatabase.Instance;
            if (Item != null && db.Objects.Contains(Item)) return;
            Item donor = db.Objects.FirstOrDefault(i => CanDonate(i) && i.displayName == "Reporter Mic")
                ?? db.Objects.FirstOrDefault(i => CanDonate(i) && i.purchasable && i.Category == ShopItemCategory.Gadgets);
            if (donor == null) { Debug.LogError("[GiveMC] No gadget to base the MC Giver on, nothing added"); return; }

            Item = UnityEngine.Object.Instantiate(donor);
            Item.name = "MCGiver";
            Item.displayName = "MC Giver";
            Item.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Item.PersistentID = ItemGuid;
            Item.itemType = global::Item.ItemType.Tool;
            Item.Category = ShopItemCategory.Gadgets;
            Item.purchasable = true;
            Item.spawnable = false;
            Item.price = Price;
            Item.quantity = 0; // 0 = unlimited
            Item.holdPos = new Vector3(0.3f, -0.3f, 0.7f);
            Item.holdRotation = new Vector3(0f, 12f, 0f);
            Item.useAlternativeHoldingPos = false;
            Item.useAlternativeHoldingRot = false;
            Sprite icon = GiverView.LoadIcon("icon.png");
            if (icon != null) Item.icon = icon;
            Item.Tooltips = new List<ItemKeyTooltip>();
            db.AddRuntimeEntry(Item);
            ReadyModels.Make(Item);
            Debug.Log("[GiveMC] MC Giver added, id " + Item.id + ", based on " + donor.name + (icon != null ? ", icon loaded" : ", icon missing"));
        }
        catch (Exception e) { Debug.LogException(e); }
    }

    static bool CanDonate(Item i)
    {
        return i != null && i.itemObject != null && i.itemObject.GetComponent<ItemInstance>() != null
            && i.itemObject.GetComponentInChildren<HandGizmo>() != null;
    }

    public static bool InHand(Player p)
    {
        return Item != null && p != null && p.data.currentItem != null && p.data.currentItem.item == Item;
    }

    // After the Tether mod, which uses Priority.Last (0), so its items keep the numbers they always had.
    public const int AfterOtherMods = -100;
}

[HarmonyPatch(typeof(MainMenuHandler), "Awake")]
public static class GiverMainMenuPatch { [HarmonyPriority(GiveMC.AfterOtherMods)] static void Prefix() { GiveMC.Register(); } }

[HarmonyPatch(typeof(SurfaceNetworkHandler), "InitSurface")]
public static class GiverInitSurfacePatch { [HarmonyPriority(GiveMC.AfterOtherMods)] static void Prefix() { GiveMC.Register(); } }
