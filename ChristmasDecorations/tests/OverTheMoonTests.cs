using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using Gingerbread;
using HarmonyLib;
using Klei.AI;

internal static class OverTheMoonTests
{
    internal static readonly Type JoyPatch = typeof(FoodEffects).Assembly.GetType("Gingerbread.OverTheMoonPatch", true);
    private static float roll;
    private static int rolls;

    private static float FixedRoll(float min, float max)
    {
        if (min != 0f || max != 100f) throw new Exception("Expected a percentage roll");
        rolls++;
        return roll;
    }

    private static IEnumerable<CodeInstruction> UseFixedRoll(IEnumerable<CodeInstruction> instructions)
    {
        var range = AccessTools.Method(typeof(UnityEngine.Random), "Range", new[] { typeof(float), typeof(float) });
        var patched = (IEnumerable<CodeInstruction>)AccessTools.Method(JoyPatch, "Transpiler")
            .Invoke(null, new object[] { instructions });
        return patched.MethodReplacer(range, AccessTools.Method(typeof(OverTheMoonTests), nameof(FixedRoll)));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CheckJoy(JoyBehaviourMonitor.Instance monitor) => throw new NotImplementedException();

    private static T Uninitialized<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    private sealed class TestDuplicant : ModifierInstance<Effects>, IStateMachineTarget
    {
        internal readonly List<EffectInstance> Active = new List<EffectInstance>();

        internal TestDuplicant() : base(null, Uninitialized<Effects>())
        {
            AccessTools.Field(typeof(Effects), "effects").SetValue(modifier, Active);
        }

        T IStateMachineTarget.GetComponent<T>() => (T)(object)modifier;
    }

    private static AttributeInstance Morale(string id, float value)
    {
        return new AttributeInstance(null, new Klei.AI.Attribute(id, id, id, id, value,
            Klei.AI.Attribute.Display.Normal, false));
    }

    internal static void Run(Db database, Action<bool, string> expect)
    {
        var effect = database.effects.Get("SXCZ_OverTheMoon");
        expect(database.effects.resources.Count(e => e.Id == effect.Id) == 1
            && RedVelvetCakeConfig.GetFoodInfo().Effects.Single() == effect.Id
            && !GingerbreadConfig.GetFoodInfo().Effects.Contains(effect.Id),
            "Red Velvet Cake grants Over the Moon once and gingerbread does not");
        expect(effect.Name == "Over the Moon" && effect.duration == 600f && effect.showInUI && !effect.isBad
            && effect.SelfModifiers.Count == 0 && effect.description == FoodEffectStrings.OVER_THE_MOON_TOOLTIP.text,
            "Over the Moon lasts one cycle and leaves morale attributes unchanged");

        // Run a copy of the native method because the Unity random call cannot be JIT-compiled outside the player.
        Harmony.ReversePatch(AccessTools.Method(typeof(JoyBehaviourMonitor.Instance), "ShouldBeOverjoyed"),
            new HarmonyMethod(typeof(OverTheMoonTests), nameof(CheckJoy)),
            AccessTools.Method(typeof(OverTheMoonTests), nameof(UseFixedRoll)));
        var dupe = new TestDuplicant();
        var monitor = Uninitialized<JoyBehaviourMonitor.Instance>();
        var morale = Morale("QualityOfLife", 23f);
        AccessTools.Field(monitor.GetType(), "<master>k__BackingField").SetValue(monitor, dupe);
        AccessTools.Field(monitor.GetType(), "qolAttribute").SetValue(monitor, morale);
        AccessTools.Field(monitor.GetType(), "expectationAttribute").SetValue(monitor, Morale("QualityOfLifeExpectation", 15f));
        roll = 0.09f;
        expect(!CheckJoy(monitor), "Without Over the Moon the native joy threshold still applies");
        var active = Uninitialized<EffectInstance>();
        active.effect = effect;
        dupe.Active.Add(active);
        morale.Attribute.BaseValue = 22f;
        rolls = 0;
        expect(!CheckJoy(monitor) && rolls == 0, "Seven excess morale cannot trigger a joy roll");
        foreach (int excess in new[] { 8, 20, 40 })
        {
            morale.Attribute.BaseValue = 15f + excess;
            float expected = excess / 96f + 2f;
            rolls = 0;
            roll = expected - 0.001f;
            bool below = CheckJoy(monitor);
            roll = expected + 0.001f;
            expect(below && !CheckJoy(monitor) && rolls == 2,
                "Over the Moon adds exactly two percentage points to one native roll at +" + excess + " morale");
        }
        dupe.Active.Clear();
        roll = 1f;
        expect(!CheckJoy(monitor), "The joy bonus ends when Over the Moon is removed");
    }
}
