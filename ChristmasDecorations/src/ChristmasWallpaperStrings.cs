namespace Gingerbread
{
    public static class ChristmasWallpaperStrings
    {
        public static LocString NAME;
        public static LocString DESC;
        public static LocString GINGERBREAD_NAME;
        public static LocString GINGERBREAD_DESC;

        static ChristmasWallpaperStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Christmas Stripe Wallpaper";
            DESC = "Alternating red and green vertical stripes.";
            GINGERBREAD_NAME = "Gingerbread Wallpaper";
            GINGERBREAD_DESC = "Not eatable.";
        }

        internal const string Prefix = "STRINGS.BLUEPRINTS.GINGERBREAD_CHRISTMAS_STRIPES.";
        internal const string GingerbreadPrefix = "STRINGS.BLUEPRINTS.GINGERBREAD_COOKIE_PRINT.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(ChristmasWallpaperStrings), typeof(ChristmasWallpaperStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
            Strings.Add(GingerbreadPrefix + "NAME", GINGERBREAD_NAME);
            Strings.Add(GingerbreadPrefix + "DESC", GINGERBREAD_DESC);
        }
    }
}
