using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gingerbread;
using HarmonyLib;

internal static class LocalizationTests
{
    internal static void Run(Harmony harmony, string directory, Action<bool, string> expect)
    {
        var localeField = AccessTools.Field(typeof(Localization), "sLocale");
        var modField = AccessTools.Field(typeof(Mod), "loadedMod");
        var originalLocale = localeField.GetValue(null);
        var originalMod = modField.GetValue(null);
        var metadata = new KMod.Mod { label = new KMod.Label { title = "Initial title" } };
        var hook = AccessTools.Method(typeof(Mod).Assembly.GetType("Gingerbread.LocalizationPatch"), "Postfix");
        var refresh = (System.Action)hook.CreateDelegate(typeof(System.Action));
        var fields = typeof(Mod).Assembly.GetTypes()
            .SelectMany(type => type.GetFields()).Where(field => field.FieldType == typeof(LocString)).ToArray();
        var english = fields.ToDictionary(field => field, field => ((LocString)field.GetValue(null)).text);
        var catalog = Localization.LoadStringsFile(Path.Combine(directory, "translations", "zh.po"), false);
        expect(Harmony.GetPatchInfo(AccessTools.Method(typeof(Localization), "Initialize"))
            .Postfixes.Any(patch => patch.PatchMethod == hook), "Christmas localization runs after native language initialization");
        expect(fields.Length == 27 && fields.Length == catalog.Count
            && fields.All(field => catalog.ContainsKey(field.DeclaringType.FullName + "." + field.Name)),
            "Packaged Chinese catalog covers every Christmas item, effect and mod description");

        try
        {
            modField.SetValue(null, metadata);
            foreach (string code in new[] { null, "zh", "en", "zh_klei", "fr", "zh", null })
            {
                bool chinese = code == "zh" || code == "zh_klei";
                localeField.SetValue(null, code == null ? null : new Localization.Locale(
                    Localization.Language.Unspecified, Localization.Direction.LeftToRight, code, ""));
                refresh();
                expect(FoodEffectStrings.RADIATION_REDUCTION_NAME.text == (chinese ? "新陈代谢" : "Radiation Reduction")
                    && FoodEffectStrings.OVER_THE_MOON_NAME.text == (chinese ? "欢天喜地" : "Over the Moon"),
                    (code ?? "default English") + ": both effect names omit the food suffix");
                expect(fields.All(field => {
                    var value = (LocString)field.GetValue(null);
                    string expected = chinese ? catalog[field.DeclaringType.FullName + "." + field.Name] : english[field];
                    return value.text == expected && value.ToString() == expected;
                }), (code ?? "default English") + ": all Christmas fields and string keys use the selected catalog or English fallback");
                var aliases = new Dictionary<string, string>
                {
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_STRIPES.NAME", ChristmasWallpaperStrings.NAME },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_STRIPES.DESC", ChristmasWallpaperStrings.DESC },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_COOKIE_PRINT.NAME", ChristmasWallpaperStrings.GINGERBREAD_NAME },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_COOKIE_PRINT.DESC", ChristmasWallpaperStrings.GINGERBREAD_DESC },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_COTTAGE_COT.NAME", ChristmasCottageCotStrings.NAME },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_COTTAGE_COT.DESC", ChristmasCottageCotStrings.DESC },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_COT.NAME", ChristmasCotStrings.NAME },
                    { "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_COT.DESC", ChristmasCotStrings.DESC },
                    { "STRINGS.ITEMS.FOOD.GINGERBREAD.NAME", GingerbreadStrings.NAME },
                    { "STRINGS.ITEMS.FOOD.GINGERBREAD.DESC", GingerbreadStrings.DESC },
                    { "STRINGS.ITEMS.FOOD.GINGERBREAD.RECIPEDESC", GingerbreadStrings.RECIPEDESC },
                    { "STRINGS.DUPLICANTS.MODIFIERS.SXCZ_RADIATIONREDUCTION.NAME", FoodEffectStrings.RADIATION_REDUCTION_NAME },
                    { "STRINGS.DUPLICANTS.MODIFIERS.SXCZ_RADIATIONREDUCTION.DESCRIPTION", FoodEffectStrings.RADIATION_REDUCTION_TOOLTIP },
                    { "STRINGS.DUPLICANTS.MODIFIERS.SXCZ_RADIATIONREDUCTION.TOOLTIP", FoodEffectStrings.RADIATION_REDUCTION_TOOLTIP },
                    { "STRINGS.ITEMS.FOOD.REDVELVETCAKE.NAME", RedVelvetCakeStrings.NAME },
                    { "STRINGS.ITEMS.FOOD.REDVELVETCAKE.DESC", RedVelvetCakeStrings.DESC },
                    { "STRINGS.ITEMS.FOOD.REDVELVETCAKE.RECIPEDESC", RedVelvetCakeStrings.RECIPEDESC },
                    { "STRINGS.DUPLICANTS.MODIFIERS.SXCZ_OVERTHEMOON.NAME", FoodEffectStrings.OVER_THE_MOON_NAME },
                    { "STRINGS.DUPLICANTS.MODIFIERS.SXCZ_OVERTHEMOON.DESCRIPTION", FoodEffectStrings.OVER_THE_MOON_TOOLTIP },
                    { "STRINGS.DUPLICANTS.MODIFIERS.SXCZ_OVERTHEMOON.TOOLTIP", FoodEffectStrings.OVER_THE_MOON_TOOLTIP },
                    { "STRINGS.BUILDINGS.PREFABS.CHRISTMASSNOWGLOBE.NAME", ChristmasSnowGlobeStrings.NAME },
                    { "STRINGS.BUILDINGS.PREFABS.CHRISTMASSNOWGLOBE.DESC", ChristmasSnowGlobeStrings.DESC },
                    { "STRINGS.BUILDINGS.PREFABS.CHRISTMASSNOWGLOBE.EFFECT", ChristmasSnowGlobeStrings.EFFECT },
                    { "STRINGS.GINGERBREAD.CHRISTMASHAT.NAME", ChristmasHatStrings.NAME },
                    { "STRINGS.BUILDINGS.PREFABS.CHRISTMASWREATH.NAME", ChristmasWreathStrings.NAME },
                    { "STRINGS.BUILDINGS.PREFABS.CHRISTMASWREATH.DESC", ChristmasWreathStrings.DESC },
                    { "STRINGS.BUILDINGS.PREFABS.CHRISTMASWREATH.EFFECT", ChristmasWreathStrings.EFFECT },
                };
                expect(aliases.All(pair => Strings.Get(pair.Key).String == pair.Value),
                    (code ?? "default English") + ": food, effect, building, hat and blueprint keys match translated text");
                expect(metadata.title == (chinese ? "圣诞装扮" : "Christmas Decorations")
                    && metadata.description == ChristmasModStrings.DESC.text,
                    (code ?? "default English") + ": mod title and description follow the selected language");
            }

            string testCode = "test_" + Guid.NewGuid().ToString("N");
            string path = Path.Combine(directory, "translations", testCode + ".po");
            try
            {
                File.WriteAllText(path,
                    "msgctxt \"Gingerbread.GingerbreadStrings.NAME\"\nmsgid \"Gingerbread\"\nmsgstr \"Catalog Cookie\"\n\n" +
                    "msgctxt \"Gingerbread.FoodEffectStrings.OVER_THE_MOON_NAME\"\nmsgid \"Over the Moon\"\nmsgstr \"Catalog Joy\"\n");
                localeField.SetValue(null, new Localization.Locale(Localization.Language.Unspecified,
                    Localization.Direction.LeftToRight, testCode, ""));
                refresh();
                expect(Strings.Get("STRINGS.ITEMS.FOOD.GINGERBREAD.NAME").String == "Catalog Cookie"
                    && Strings.Get("STRINGS.ITEMS.FOOD.REDVELVETCAKE.NAME").String == "Red Velvet Cake",
                    "A partial external catalog changes the food name and keeps missing translations in English");
                AccessTools.Method(typeof(Mod), "RegisterStrings").Invoke(null, null);
                GingerbreadConfig.GetFoodInfo();
                expect(Strings.Get("STRINGS.ITEMS.FOOD.GINGERBREAD.NAME").String == "Catalog Cookie",
                    "Later prefab and text registration preserve catalog translations");
                expect(Strings.Get("STRINGS.DUPLICANTS.MODIFIERS.SXCZ_OVERTHEMOON.NAME").String == "Catalog Joy"
                    && Strings.Get("STRINGS.DUPLICANTS.MODIFIERS.SXCZ_RADIATIONREDUCTION.NAME").String == "Radiation Reduction",
                    "Shared effects retain partial catalog translations and English fallback after registration");
            }
            finally { File.Delete(path); }
        }
        finally
        {
            localeField.SetValue(null, originalLocale);
            modField.SetValue(null, originalMod);
            refresh();
        }
    }
}
