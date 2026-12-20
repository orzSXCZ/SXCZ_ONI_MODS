namespace Gingerbread
{
    public static class ChristmasWreathStrings
    {
        public static LocString NAME;
        public static LocString DESC;
        public static LocString EFFECT;

        static ChristmasWreathStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Wreath";
            DESC = "Berries, petals and ribbons adorn a wooden wreath, bringing festive cheer to the colony.";
            EFFECT = "Increases Decor in the surrounding area.";
        }

        private const string Prefix = "STRINGS.BUILDINGS.PREFABS.CHRISTMASWREATH.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(ChristmasWreathStrings), typeof(ChristmasWreathStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
            Strings.Add(Prefix + "EFFECT", EFFECT);
        }
    }
}
