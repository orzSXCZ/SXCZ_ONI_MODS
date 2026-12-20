namespace Gingerbread
{
    public static class RedVelvetCakeStrings
    {
        public static LocString NAME;
        public static LocString DESC;
        public static LocString RECIPEDESC;

        static RedVelvetCakeStrings() => ResetToEnglish();

        internal static void ResetToEnglish()
        {
            NAME = "Red Velvet Cake";
            DESC = "Two layers of red cake with soft white frosting, baked for a festive feast.";
            RECIPEDESC = "Bake Sleet Wheat Grain, Raw Egg and Bristle Berry into Red Velvet Cake.";
        }

        private const string Prefix = "STRINGS.ITEMS.FOOD.REDVELVETCAKE.";

        internal static void Register()
        {
            LocString.CreateLocStringKeys(typeof(RedVelvetCakeStrings), typeof(RedVelvetCakeStrings).Namespace + ".");
            Strings.Add(Prefix + "NAME", NAME);
            Strings.Add(Prefix + "DESC", DESC);
            Strings.Add(Prefix + "RECIPEDESC", RECIPEDESC);
        }

        internal static string Name => Strings.Get(Prefix + "NAME");
        internal static string Description => Strings.Get(Prefix + "DESC");
        internal static string RecipeDescription => Strings.Get(Prefix + "RECIPEDESC");
    }
}
