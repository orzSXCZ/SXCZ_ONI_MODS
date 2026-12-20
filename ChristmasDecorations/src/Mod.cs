using System.IO;
using HarmonyLib;

namespace Gingerbread
{
    public sealed class Mod : KMod.UserMod2
    {
        private static KMod.Mod loadedMod;

        public override void OnLoad(Harmony harmony)
        {
            loadedMod = mod;
            RegisterStrings();
            base.OnLoad(harmony);
            UnityEngine.Debug.Log("[gingerbread] Christmas Decorations 1.0.0 loaded.");
        }

        internal static void RegisterStrings()
        {
            GingerbreadStrings.Register();
            RedVelvetCakeStrings.Register();
            FoodEffectStrings.Register();
            ChristmasWreathStrings.Register();
            ChristmasSnowGlobeStrings.Register();
            ChristmasWallpaperStrings.Register();
            ChristmasHatStrings.Register();
            ChristmasCotStrings.Register();
            ChristmasCottageCotStrings.Register();
            LocString.CreateLocStringKeys(typeof(ChristmasModStrings), typeof(ChristmasModStrings).Namespace + ".");
            if (loadedMod != null)
            {
                loadedMod.title = ChristmasModStrings.NAME;
                loadedMod.description = ChristmasModStrings.DESC;
            }
        }

        internal static void InitializeLocalization()
        {
            GingerbreadStrings.ResetToEnglish();
            RedVelvetCakeStrings.ResetToEnglish();
            FoodEffectStrings.ResetToEnglish();
            ChristmasWreathStrings.ResetToEnglish();
            ChristmasSnowGlobeStrings.ResetToEnglish();
            ChristmasWallpaperStrings.ResetToEnglish();
            ChristmasHatStrings.ResetToEnglish();
            ChristmasCotStrings.ResetToEnglish();
            ChristmasCottageCotStrings.ResetToEnglish();
            ChristmasModStrings.ResetToEnglish();
            Localization.RegisterForTranslation(typeof(GingerbreadStrings));
            string code = Localization.GetLocale()?.Code;
            string directory = Path.Combine(Path.GetDirectoryName(typeof(Mod).Assembly.Location), "translations");
            string path = Path.Combine(directory, code + ".po");
            if (!File.Exists(path) && code == "zh_klei") path = Path.Combine(directory, "zh.po");
            if (File.Exists(path))
                Localization.OverloadStrings(Localization.LoadStringsFile(path, false));
            RegisterStrings();
        }

        public static void RegisterPlan()
        {
            ChristmasWreathStrings.Register();
            ChristmasSnowGlobeStrings.Register();
            var plan = TUNING.BUILDINGS.PLANORDER.Find(p => p.category == new HashedString("Furniture"));
            if (!plan.buildingAndSubcategoryData.Exists(p => p.Key == ChristmasWreathConfig.ID))
                ModUtil.AddBuildingToPlanScreen("Furniture", ChristmasWreathConfig.ID, "decor", "Canvas");
            if (!plan.buildingAndSubcategoryData.Exists(p => p.Key == ChristmasSnowGlobeConfig.ID))
                ModUtil.AddBuildingToPlanScreen("Furniture", ChristmasSnowGlobeConfig.ID, "decor", ChristmasWreathConfig.ID);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class BuildingPlanPatch
    {
        private static void Prefix() => Mod.RegisterPlan();
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class LocalizationPatch
    {
        private static void Postfix() => Mod.InitializeLocalization();
    }

    [HarmonyPatch(typeof(GourmetCookingStationConfig), "ConfigureRecipes")]
    internal static class RecipePatch
    {
        private static void Postfix()
        {
            GingerbreadRecipe.Register();
            RedVelvetCakeRecipe.Register();
        }
    }
}
