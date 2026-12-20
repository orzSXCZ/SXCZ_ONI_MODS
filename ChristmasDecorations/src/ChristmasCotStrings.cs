namespace Gingerbread
{
    public static class ChristmasCotStrings
    {
        public static LocString NAME;
        public static LocString DESC;

        static ChristmasCotStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Christmas Good Job Cot";
            DESC = "A cot decorated with colorful lights.";
        }

        internal const string Prefix = "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_COT.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(ChristmasCotStrings), typeof(ChristmasCotStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
        }
    }
}
