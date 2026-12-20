using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using FoodInfo = EdiblesManager.FoodInfo;

namespace Gingerbread
{
    public static class FoodEffects
    {
        public const string RadiationReduction = "SXCZ_RadiationReduction";
        public const string OverTheMoon = "SXCZ_OverTheMoon";

        public static FoodInfo WithRadiationReduction(this FoodInfo food) =>
            Add(food, RadiationReduction, DlcManager.EXPANSION1);

        public static FoodInfo WithOverTheMoon(this FoodInfo food) => Add(food, OverTheMoon);

        private static FoodInfo Add(FoodInfo food, string id, string[] requiredDlc = null)
        {
            if (food.Effects.Contains(id)) return food;
            return food.AddEffects(new List<string> { id }, requiredDlc);
        }

        internal static void Register(Db database)
        {
            FoodEffectStrings.Register();
            if (!database.effects.Exists(RadiationReduction))
            {
                var effect = new Effect(RadiationReduction, FoodEffectStrings.RADIATION_REDUCTION_NAME,
                    FoodEffectStrings.RADIATION_REDUCTION_TOOLTIP, 600f, true, false, false);
                effect.Add(new AttributeModifier("RadiationRecovery", -50f / 600f, effect.Name));
                database.effects.Add(effect);
            }
            if (!database.effects.Exists(OverTheMoon))
            {
                database.effects.Add(new Effect(OverTheMoon, FoodEffectStrings.OVER_THE_MOON_NAME,
                    FoodEffectStrings.OVER_THE_MOON_TOOLTIP, 600f, true, false, false));
            }
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class FoodEffectRegistrationPatch
    {
        private static void Postfix(Db __instance) => FoodEffects.Register(__instance);
    }
}
