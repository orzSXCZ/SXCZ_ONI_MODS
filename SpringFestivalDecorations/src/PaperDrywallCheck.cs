using System;
using HarmonyLib;
using UnityEngine;

namespace SXCZ.CNY {
    // Observe the final placement check. Never change a cell, the result, or the failure reason.
    [HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.IsValidPlaceLocation),
        new Type[] { typeof(GameObject), typeof(int), typeof(Orientation), typeof(bool), typeof(string), typeof(bool) },
        new ArgumentType[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal,
            ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
    internal static class PaperDrywallCheck {
        private static int lastCell = -1;
        private static string lastReason;
        private static GameObject lastWall;
        private static int logged;

        internal static void Postfix(BuildingDef __instance, int __1, string __4, bool __result) {
            if (__instance.PrefabID != ExteriorWallConfig.ID || !Grid.IsValidCell(__1) || logged >= 20) return;
            var paper = Grid.Objects[__1, (int)ObjectLayer.Canvases];
            if (paper == null) return;
            var building = paper.GetComponent<Building>();
            if (building == null || building.Def == null) return;
            string id = building.Def.PrefabID;
            if (id != WindowPaperConfig.ID && !FestivalPapercutMenu.LegacyIds.Contains(id)) return;
            var wall = Grid.Objects[__1, (int)ObjectLayer.Backwall];
            string reason = __result ? "allowed" : "blocked: " + __4;
            if (lastCell == __1 && lastReason == reason && lastWall == wall) return;
            lastCell = __1;
            lastReason = reason;
            lastWall = wall;
            logged++;
            var replacement = Grid.Objects[__1, (int)ObjectLayer.ReplacementBackwall];
            Log.Info($"Drywall at {__1} with {id}: {reason}, wall={Describe(wall)}, replacement={Describe(replacement)}");
        }

        private static string Describe(GameObject go) => go == null ? "empty" : go.name;
    }
}
