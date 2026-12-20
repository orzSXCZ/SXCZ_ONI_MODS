using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Klei.AI;

namespace Gingerbread
{
    [HarmonyPatch(typeof(JoyBehaviourMonitor.Instance), nameof(JoyBehaviourMonitor.Instance.ShouldBeOverjoyed))]
    internal static class OverTheMoonPatch
    {
        private static float ApplyBonus(float chance, JoyBehaviourMonitor.Instance monitor)
        {
            return monitor.GetComponent<Effects>().HasEffect(FoodEffects.OverTheMoon) ? chance + 2f : chance;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // The game computes a percentage after the morale check and rolls once against it.
            var reRange = AccessTools.Method(typeof(MathUtil), nameof(MathUtil.ReRange));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (!instruction.Calls(reRange)) continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return CodeInstruction.Call(typeof(OverTheMoonPatch), nameof(ApplyBonus));
            }
        }
    }
}
