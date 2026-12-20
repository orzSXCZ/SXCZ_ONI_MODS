namespace Gingerbread
{
    public static class ChristmasModStrings
    {
        public static LocString NAME;
        public static LocString DESC;

        static ChristmasModStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Christmas Decorations";
            DESC = "Don’t forget to take good care of yourself.\nWith love and peace, Merry Christmas.";
        }
    }
}
