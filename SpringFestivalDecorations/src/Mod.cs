using System;
using System.IO;
using HarmonyLib;
using Newtonsoft.Json;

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
            } catch (Exception ex) {
                Config = new Options();
                Log.Warn("Invalid settings. Using defaults. " + ex.Message);
            }
            base.OnLoad(harmony);
            Log.Info("0.4.11 loaded. Lion=" + Config.lionSuit);
        }
    }
    public sealed class Options {
        public bool lionSuit = true;
    }
    internal static class Log {
        public static void Info(string s) { UnityEngine.Debug.Log("[SXCZ.CNY] " + s); }
        public static void Warn(string s) { UnityEngine.Debug.LogWarning("[SXCZ.CNY] " + s); }
    }
}
