namespace Gingerbread
{
    public static class FoodEffectStrings
    {
        public static LocString RADIATION_REDUCTION_NAME;
        public static LocString RADIATION_REDUCTION_TOOLTIP;
        public static LocString OVER_THE_MOON_NAME;
        public static LocString OVER_THE_MOON_TOOLTIP;

        static FoodEffectStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            RADIATION_REDUCTION_NAME = "Radiation Reduction";
            RADIATION_REDUCTION_TOOLTIP = "Removes an additional 50 rads per cycle for 1 cycle.";
            OVER_THE_MOON_NAME = "Over the Moon";
            OVER_THE_MOON_TOOLTIP = "This Duplicant is in high spirits and more likely to trigger an Overjoyed Response.";
        }

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(FoodEffectStrings), typeof(FoodEffectStrings).Namespace + ".");
            RegisterModifier(FoodEffects.RadiationReduction, RADIATION_REDUCTION_NAME, RADIATION_REDUCTION_TOOLTIP);
            RegisterModifier(FoodEffects.OverTheMoon, OVER_THE_MOON_NAME, OVER_THE_MOON_TOOLTIP);
        }

        private static void RegisterModifier(string id, LocString name, LocString tooltip)
        {
            string prefix = "STRINGS.DUPLICANTS.MODIFIERS." + id.ToUpperInvariant() + ".";
            Strings.Add(prefix + "NAME", name);
            Strings.Add(prefix + "DESCRIPTION", tooltip);
            Strings.Add(prefix + "TOOLTIP", tooltip);
        }
    }
}
