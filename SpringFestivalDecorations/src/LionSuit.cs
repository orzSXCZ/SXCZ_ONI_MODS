using System;
using Database;
using HarmonyLib;
using Groups = InventoryOrganization.PermitSubcategories;

namespace SXCZ.CNY {
    // Only publish wardrobe choices. The game owns selection, overrides and saves.
    internal static class LionSuitCatalog {
        internal static readonly (string key, PermitCategory category, string label, string subcategory)[] Parts = {
            ("atmo_helmet", PermitCategory.AtmoSuitHelmet, "头盔", Groups.ATMOSUIT_HELMETS_BASIC),
            ("atmosuit", PermitCategory.AtmoSuitBody, "连体服", Groups.ATMOSUIT_BODIES_BASIC)
        };

        internal static void Register(BlueprintCollection catalog, string key, string title, params string[] extras) {
            string outfitId = "sxcz_cny_outfit_" + key;
            if (catalog.outfits.Exists(o => o.Id == outfitId)) return;
            // Omit default slots. The visonly_ IDs are for mannequin previews.
            var ids = new string[Parts.Length + extras.Length];
            Array.Copy(extras, 0, ids, Parts.Length, extras.Length);
            var items = new ClothingItemInfo[Parts.Length];
            for (int i = 0; i < Parts.Length; i++) {
                var part = Parts[i];
                string id = "sxcz_cny_" + part.key + "_" + key;
                string anim = id + "_kanim";
                if (catalog.clothingItems.Exists(item => item.id == id) ||
                    !Assets.TryGetAnim(anim, out var file) || file == null) {
                    Log.Warn("Skipping " + outfitId + " (duplicate ID or missing animation): " + id);
                    return;
                }
                ids[i] = id;
                items[i] = new ClothingItemInfo(id, title + " · " + part.label,
                    title + "气压服的" + part.label + "。", part.category, PermitRarity.Universal,
                    anim, null, null);
            }
            var outfit = new ClothingOutfitResource(outfitId, ids, title,
                ClothingOutfitUtility.OutfitType.AtmoSuit, null, null);
            catalog.clothingItems.AddRange(items);
            catalog.outfits.Add(outfit);
            Log.Info("Registered " + outfitId + " with two custom wardrobe items");
        }
    }

    [HarmonyPatch(typeof(InventoryOrganization), "GenerateSubcategories")]
    internal static class LionSuitInventoryPatch {
        private static void Postfix() {
            if (!Mod.Config.lionSuit) return;
            var map = InventoryOrganization.subcategoryIdToPermitIdsMap;
            foreach (var part in LionSuitCatalog.Parts) {
                if (!map.TryGetValue(part.subcategory, out var ids)) continue;
                ids.Add("sxcz_cny_" + part.key + "_lion");
                ids.Add("sxcz_cny_" + part.key + "_white_lion");
            }
        }
    }

    [HarmonyPatch(typeof(Blueprints_Default), "SetupBlueprints")]
    internal static class LionSuitBlueprintPatch {
        private static void Postfix(Blueprints_Default __instance) {
            if (!Mod.Config.lionSuit) return;
            try {
                LionSuitCatalog.Register(__instance.blueprintCollection, "lion", "红黑醒狮");
                LionSuitCatalog.Register(__instance.blueprintCollection, "white_lion", "白头彩狮", "AtmoShoesBasicYellow");
            } catch (Exception ex) {
                Log.Warn("Could not register lion wardrobe items. " + ex);
            }
        }
    }
}
