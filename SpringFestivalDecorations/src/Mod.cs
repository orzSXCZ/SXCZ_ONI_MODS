using System;
using System.IO;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace SXCZ.CNY {
    public sealed class Mod : KMod.UserMod2 {
        public static Options Config = new Options();
        public override void OnLoad(Harmony harmony) {
            try {
                string directory=mod?.ContentPath;
                if(string.IsNullOrEmpty(directory))directory=Path.GetDirectoryName(typeof(Mod).Assembly.Location);
                var file = Path.Combine(directory, "settings.json");
                if (File.Exists(file))
                    Config = JsonConvert.DeserializeObject<Options>(File.ReadAllText(file)) ?? new Options();
                Config.lionScale = Rules.Scale(Config.lionScale);
                Config.dragonScale = Rules.Scale(Config.dragonScale);
            } catch (Exception ex) {
                Config = new Options();
                Log.Warn("Invalid settings. Using defaults. " + ex.Message);
            }
            base.OnLoad(harmony);
            Log.Info("0.1.0 loaded. Lion=" + Config.lionSuit + " Dragon=" + Config.dragonGrub);
        }
    }
    public sealed class Options {
        public bool lionSuit = true, dragonGrub = true, diagnostics = false;
        public float lionScale = 1f, dragonScale = 1f;
    }
    internal static class Log {
        public static void Info(string s) { UnityEngine.Debug.Log("[SXCZ.CNY] " + s); }
        public static void Warn(string s) { UnityEngine.Debug.LogWarning("[SXCZ.CNY] " + s); }
    }
    internal static class Text {
        public static bool Chinese {
            get {
                string code = Localization.GetLocale()?.Code;
                return code != null && code.StartsWith("zh",StringComparison.OrdinalIgnoreCase);
            }
        }
        public static string In(string zh, string en) { return Chinese ? zh : en; }
    }
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class Plans {
        static bool inserted;
        static void Prefix() {
            foreach (var item in Catalog.All) {
                string key = "STRINGS.BUILDINGS.PREFABS." + item.Id.ToUpperInvariant() + ".";
                Strings.Add(key+"NAME", Text.In(item.Zh,item.En));
                Strings.Add(key+"DESC", Text.In(item.ZhDesc,item.EnDesc));
                Strings.Add(key+"EFFECT", Text.In(item.ZhEffect,item.EnEffect));
                if (!inserted) {
                    string family;
                    string peer=item==Catalog.Lantern ? "CeilingLight" : "Canvas";
                    if(!TUNING.BUILDINGS.PLANSUBCATEGORYSORTING.TryGetValue(peer,out family)) family="uncategorized";
                    TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[item.Id]=family;
                    ModUtil.AddBuildingToPlanScreen("Furniture",item.Id,family);
                }
            }
            inserted=true;
        }
    }
}
