using System;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("RocketSurvivors.Tests")]

namespace RocketSurvivors
{
    public sealed class Mod : KMod.UserMod2
    {
        internal static KMod.Mod Loaded;

        public override void OnLoad(Harmony harmony)
        {
            Loaded = mod;
            base.OnLoad(harmony);
            Debug.Log("[RocketSurvivors] 0.1.0 loaded");
        }
    }

    public static class IntroStrings
    {
        public static LocString MOD_TITLE;
        public static LocString MOD_DESCRIPTION;

        static IntroStrings() => Reset();

        internal static void Reset()
        {
            MOD_TITLE = "Rocket Survivors";
            MOD_DESCRIPTION = "Pick your crew, survive a rocket breakup and start a new colony on the surface. Applies to new Spaced Out! games.";
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Initialize))]
    internal static class LanguagePatch
    {
        internal static void Postfix()
        {
            Apply(Localization.GetLocale()?.Code,
                Path.Combine(Path.GetDirectoryName(typeof(Mod).Assembly.Location), "translations"));
        }

        internal static void Apply(string code, string directory)
        {
            IntroStrings.Reset();
            Localization.RegisterForTranslation(typeof(IntroStrings));
            if (!string.IsNullOrEmpty(code))
            {
                string path = Path.Combine(directory, code + ".po");
                if (code == "zh_klei" && !File.Exists(path)) path = Path.Combine(directory, "zh.po");
                if (File.Exists(path))
                    Localization.OverloadStrings(Localization.LoadStringsFile(path, false));
            }
            LocString.CreateLocStringKeys(typeof(IntroStrings), typeof(IntroStrings).Namespace + ".");
            if (Mod.Loaded != null)
            {
                Mod.Loaded.title = IntroStrings.MOD_TITLE;
                Mod.Loaded.description = IntroStrings.MOD_DESCRIPTION;
            }
        }
    }

    // Only the starting crew reaches this hook. Immigration and loading a colony do not.
    [HarmonyPatch(typeof(NewBaseScreen), "SpawnMinions")]
    internal static class CrewPatch
    {
        private static Game armedGame;

        private static void Postfix()
        {
            armedGame = DlcManager.IsExpansion1Active() && !SaveLoader.Instance.loadedFromSave
                ? Game.Instance : null;
        }

        internal static bool Take(Game current, bool loaded, bool expansion)
        {
            var expected = armedGame;
            armedGame = null;
            return !loaded && expansion && !ReferenceEquals(current, null) && ReferenceEquals(expected, current);
        }
    }

    [HarmonyPatch(typeof(WattsonMessage), "OnActivate")]
    internal static class BeginPatch
    {
        private static bool Prefix(WattsonMessage __instance, GameObject ___dialog, Image ___bg)
        {
            try
            {
                if (!CrewPatch.Take(Game.Instance, SaveLoader.Instance.loadedFromSave, DlcManager.IsExpansion1Active()))
                    return true;
                Intro intro = Intro.Prepare(__instance);
                if (intro == null)
                {
                    Debug.LogWarning("[RocketSurvivors] No safe landing site or unusual crew. Keeping the stock introduction.");
                    return true;
                }
                intro.Begin(___dialog, ___bg);
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[RocketSurvivors] Stock introduction retained. " + ex);
                return true;
            }
        }
    }
}
