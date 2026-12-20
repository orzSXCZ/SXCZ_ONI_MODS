namespace Gingerbread
{
    public static class ChristmasSnowGlobeStrings
    {
        public static LocString NAME;
        public static LocString DESC;
        public static LocString EFFECT;

        static ChristmasSnowGlobeStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Snow Globe";
            DESC = "Here, it’s always winter and always Christmas.";
            EFFECT = "Moderately increases Decor in the surrounding area.";
        }

        private const string Prefix = "STRINGS.BUILDINGS.PREFABS.CHRISTMASSNOWGLOBE.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(ChristmasSnowGlobeStrings), typeof(ChristmasSnowGlobeStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
            Strings.Add(Prefix + "EFFECT", EFFECT);
        }
    }
}
