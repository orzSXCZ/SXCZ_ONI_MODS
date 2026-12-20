namespace Gingerbread
{
    public static class ChristmasHatStrings
    {
        public static LocString NAME;

        static ChristmasHatStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Christmas Hat";
        }

        internal const string Name = "STRINGS.GINGERBREAD.CHRISTMASHAT.NAME";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(ChristmasHatStrings), typeof(ChristmasHatStrings).Namespace + ".");
            Strings.Add(Name, NAME);
        }
    }
}
