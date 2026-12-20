using Database;
using HarmonyLib;

namespace Gingerbread
{
    public static class ChristmasCottageCot
    {
        public const string ID = "gingerbread_christmas_cottage_cot";
        public const string Anim = "christmascottagecot_kanim";

        internal static void Register(BlueprintCollection collection)
        {
            ChristmasCottageCotStrings.Register();
            if (collection.buildingFacades.Exists(facade => facade.id == ID)) return;
            collection.buildingFacades.Add(new BuildingFacadeInfo(ID,
                Strings.Get(ChristmasCottageCotStrings.Prefix + "NAME"),
                Strings.Get(ChristmasCottageCotStrings.Prefix + "DESC"),
                PermitRarity.Universal, BedConfig.ID, Anim));
        }
    }

    [HarmonyPatch(typeof(Blueprints_Default), nameof(Blueprints_Default.SetupBuildingFacades))]
    internal static class ChristmasCottageCotBlueprintPatch
    {
        private static void Postfix(Blueprints_Default __instance)
        {
            ChristmasCottageCot.Register(__instance.blueprintCollection);
        }
    }

    [HarmonyPatch(typeof(InventoryOrganization), "GenerateSubcategories")]
    internal static class ChristmasCottageCotInventoryPatch
    {
        private static void Postfix()
        {
            var beds = InventoryOrganization.subcategoryIdToPermitIdsMap[
                InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT];
            if (!beds.Contains(ChristmasCottageCot.ID)) beds.Add(ChristmasCottageCot.ID);
        }
    }
}
