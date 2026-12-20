using HarmonyLib;

namespace Gingerbread
{
    internal static class ChristmasCotGlow
    {
        internal const string GlowSymbol = "hermit_bulb_halo";

        internal static void Refresh(BuildingFacade facade)
        {
            if (facade.GetComponent<BuildingComplete>() == null) return;
            if (facade.CurrentFacade == ChristmasCot.ID)
            {
                var glow = Assets.GetAnim("lonely_dupe_home_kanim").GetData().build.GetSymbol("bar");
                facade.GetComponent<KBatchedAnimController>().SetupSymbolOverriding()
                    .AddSymbolOverride(GlowSymbol, glow);
            }
            else
            {
                facade.GetComponent<SymbolOverrideController>()?.RemoveSymbolOverride(GlowSymbol);
            }
        }
    }

    // ChangeBuilding handles facade selection, restoration on load and reset.
    [HarmonyPatch(typeof(BuildingFacade), "ChangeBuilding")]
    internal static class ChristmasCotGlowPatch
    {
        private static void Postfix(BuildingFacade __instance)
        {
            ChristmasCotGlow.Refresh(__instance);
        }
    }
}
