namespace Gingerbread
{
    public static class GingerbreadStrings
    {
        public static LocString NAME;
        public static LocString DESC;
        public static LocString RECIPEDESC;

        static GingerbreadStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Gingerbread";
            DESC = "An I had but one penny in the world, thou shouldst have it to buy gingerbread!\n— William Shakespeare, Love’s Labour’s Lost";
            RECIPEDESC = "Bake Sleet Wheat Grain, Pincha Peppernut and Raw Egg into Gingerbread cookies.";
        }

        private const string Prefix = "STRINGS.ITEMS.FOOD.GINGERBREAD.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(GingerbreadStrings), typeof(GingerbreadStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
            Strings.Add(Prefix + "RECIPEDESC", RECIPEDESC);
        }

        internal static string Name => Strings.Get(Prefix + "NAME");
        internal static string Description => Strings.Get(Prefix + "DESC");
        internal static string RecipeDescription => Strings.Get(Prefix + "RECIPEDESC");
    }
}
