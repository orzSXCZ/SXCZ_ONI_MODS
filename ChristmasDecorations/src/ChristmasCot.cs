using Database;
using HarmonyLib;

namespace Gingerbread
{
    public static class ChristmasCot
    {
        public const string ID = "gingerbread_christmas_cot";
        public const string Anim = "christmascot_kanim";

        internal static void Register(BlueprintCollection collection)
        {
            ChristmasCotStrings.Register();
            if (collection.buildingFacades.Exists(facade => facade.id == ID)) return;
            collection.buildingFacades.Add(new BuildingFacadeInfo(ID,
                Strings.Get(ChristmasCotStrings.Prefix + "NAME"),
                Strings.Get(ChristmasCotStrings.Prefix + "DESC"),
                PermitRarity.Universal, BedConfig.ID, Anim));
        }
    }

    [HarmonyPatch(typeof(Blueprints_Default), nameof(Blueprints_Default.SetupBuildingFacades))]
    internal static class ChristmasCotBlueprintPatch
    {
        private static void Postfix(Blueprints_Default __instance)
        {
            ChristmasCot.Register(__instance.blueprintCollection);
        }
    }

    [HarmonyPatch(typeof(InventoryOrganization), "GenerateSubcategories")]
    internal static class ChristmasCotInventoryPatch
    {
        private static void Postfix()
        {
            var beds = InventoryOrganization.subcategoryIdToPermitIdsMap[
                InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT];
            if (!beds.Contains(ChristmasCot.ID)) beds.Add(ChristmasCot.ID);
        }
    }
}
