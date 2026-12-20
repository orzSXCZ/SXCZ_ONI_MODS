using Database;
using HarmonyLib;

namespace Gingerbread
{
    public static class ChristmasWallpaper
    {
        public const string ID = "gingerbread_christmas_stripes";
        public const string Anim = "christmaswallpaper_kanim";
        public const string GingerbreadID = "gingerbread_cookie_print";
        public const string GingerbreadAnim = "gingerbreadwallpaper_kanim";

        internal static void Register(BlueprintCollection collection)
        {
            ChristmasWallpaperStrings.Register();
            RegisterFacade(collection, ID, Anim, ChristmasWallpaperStrings.Prefix);
            RegisterFacade(collection, GingerbreadID, GingerbreadAnim, ChristmasWallpaperStrings.GingerbreadPrefix);
        }

        private static void RegisterFacade(BlueprintCollection collection, string id, string anim, string prefix)
        {
            if (collection.buildingFacades.Exists(facade => facade.id == id)) return;
            collection.buildingFacades.Add(new BuildingFacadeInfo(id,
                Strings.Get(prefix + "NAME"), Strings.Get(prefix + "DESC"),
                PermitRarity.Universal, ExteriorWallConfig.ID, anim));
        }
    }

    [HarmonyPatch(typeof(Blueprints_Default), nameof(Blueprints_Default.SetupBuildingFacades))]
    internal static class ChristmasWallpaperBlueprintPatch
    {
        private static void Postfix(Blueprints_Default __instance)
        {
            ChristmasWallpaper.Register(__instance.blueprintCollection);
        }
    }

    [HarmonyPatch(typeof(InventoryOrganization), "GenerateSubcategories")]
    internal static class ChristmasWallpaperInventoryPatch
    {
        private static void Postfix()
        {
            var wallpapers = InventoryOrganization.subcategoryIdToPermitIdsMap[
                InventoryOrganization.PermitSubcategories.BUILDING_WALLPAPER_FANCY];
            if (!wallpapers.Contains(ChristmasWallpaper.ID)) wallpapers.Add(ChristmasWallpaper.ID);
            if (!wallpapers.Contains(ChristmasWallpaper.GingerbreadID)) wallpapers.Add(ChristmasWallpaper.GingerbreadID);
        }
    }
}
