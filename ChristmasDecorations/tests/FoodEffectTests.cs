using System;
using System.Linq;
using Gingerbread;

internal static class FoodEffectTests
{
    private static bool expansionAvailable = true;

    internal static bool CheckDlc(string[] required, ref bool __result)
    {
        __result = expansionAvailable || required == null || !required.Contains("EXPANSION1_ID");
        return false;
    }

    internal static void Run(Db database, Action<bool, string> expect)
    {
        var effect = database.effects.Get("SXCZ_RadiationReduction");
        expect(effect != null && database.effects.resources.Count(e => e.Id == FoodEffects.RadiationReduction) == 1
            && GingerbreadConfig.GetFoodInfo().Effects.Count(id => id == effect.Id) == 1,
            "Repeated database initialization registers Radiation Reduction once for gingerbread");
        expect(effect.duration == 600f && effect.showInUI && !effect.isBad
            && effect.Name == "Radiation Reduction" && effect.description == FoodEffectStrings.RADIATION_REDUCTION_TOOLTIP.text,
            "Radiation Reduction lasts one cycle and is visible in the UI");
        var modifier = effect.SelfModifiers.Single();
        expect(modifier.AttributeId == "RadiationRecovery" && !modifier.IsMultiplier
            && Math.Abs(modifier.Value * 600f + 50f) < 0.0001f,
            "Radiation Reduction removes 50 rads per cycle without changing radiation resistance");

        Strings.Add("STRINGS.ITEMS.FOOD.TESTSNACK.NAME", "Test Snack");
        Strings.Add("STRINGS.ITEMS.FOOD.TESTSNACK.DESC", "Test food with two effects");
        var snack = new EdiblesManager.FoodInfo("TestSnack", 1000f, 0, 255f, 277f, 600f, true);
        snack.Effects.Add("GoodEats");
        expansionAvailable = false;
        snack.WithRadiationReduction().WithOverTheMoon();
        expansionAvailable = true;
        expect(snack.Effects.SequenceEqual(new[] { "GoodEats", "SXCZ_OverTheMoon" }),
            "Without Spaced Out a new food keeps its own effect and Over the Moon");
        snack.WithOverTheMoon().WithRadiationReduction().WithRadiationReduction();
        expect(snack.Effects.SequenceEqual(new[] { "GoodEats", "SXCZ_OverTheMoon", "SXCZ_RadiationReduction" }),
            "A new food can combine both effects without duplicate entries");
        expect(ReferenceEquals(database.effects.Get(snack.Effects[1]),
                database.effects.Get(RedVelvetCakeConfig.GetFoodInfo().Effects.Single()))
            && ReferenceEquals(database.effects.Get(snack.Effects[2]), effect),
            "All foods share the same native effect definitions");
    }
}
