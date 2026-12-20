namespace Gingerbread
{
    public static class ChristmasCottageCotStrings
    {
        public static LocString NAME;
        public static LocString DESC;

        static ChristmasCottageCotStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Christmas Cottage Cot";
            DESC = "A warm quilt covers the bed.";
        }

        internal const string Prefix = "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_COTTAGE_COT.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(ChristmasCottageCotStrings), typeof(ChristmasCottageCotStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
        }
    }
}
