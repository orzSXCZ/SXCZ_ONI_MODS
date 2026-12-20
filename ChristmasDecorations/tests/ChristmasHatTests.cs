using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using Gingerbread;
using HarmonyLib;
using UnityEngine;

internal static class ChristmasHatTests
{
    private static KAnimFile hatFile;
    private static KAnimFileData hatData;
    private static KAnim.Build hatBuild;
    private static Sprite hatIcon;

    private static T Uninitialized<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));
    private static bool SkipUnity() => false;
    private static bool GetAnim(HashedString name, ref KAnimFile __result)
    {
        if (name != new HashedString(ChristmasHat.Anim)) return true;
        __result = hatFile;
        return false;
    }
    private static bool GetData(KAnimFile __instance, ref KAnimFileData __result)
    {
        if (!ReferenceEquals(__instance, hatFile)) return true;
        __result = hatData;
        return false;
    }
    private static bool GetBuild(KAnimFileData __instance, ref KAnim.Build __result)
    {
        if (!ReferenceEquals(__instance, hatData)) return true;
        __result = hatBuild;
        return false;
    }
    private static bool GetIcon(KAnimFile animFile, string animName, bool centered, ref Sprite __result)
    {
        if (!ReferenceEquals(animFile, hatFile)) return true;
        if (animName != "ui" || !centered) throw new Exception("Hat icon did not request the centered UI frame.");
        __result = hatIcon;
        return false;
    }

    internal static Db Run(Harmony harmony, string mod, Action<bool, string> expect)
    {
        string folder = Path.Combine(mod, "anim", "assets", "christmashat");
        var data = new KBatchGroupData(new HashedString("christmashat-test"));
        hatData = new KAnimFileData(ChristmasHat.Anim);
        var buildReader = new FastReader(File.ReadAllBytes(Path.Combine(folder, "christmashat_build.bytes")));
        int index = KGlobalAnimParser.ParseBuildData(data, new KAnimHashedString(ChristmasHat.Anim),
            buildReader, new List<Texture2D> { null });
        KGlobalAnimParser.PostParse(data);
        hatBuild = data.GetBuild(index);
        var symbol = hatBuild.GetSymbol(ChristmasHat.ID);
        expect(buildReader.IsFinished && symbol != null && symbol.numFrames == 4
            && Enumerable.Range(0, 4).All(frame => symbol.GetFrameIdx(frame) >= 0),
            "Native BILD parser accepts all four Christmas hat accessory frames");
        expect(Enumerable.Range(0, 4).Select(frame => symbol.GetFrame(frame, data).uvMin).Distinct().Count() == 4,
            "Each native hat angle selects a separate approved texture region");
        expect(Enumerable.Range(0, 4).All(frame => {
            var f = symbol.GetFrame(frame, data);
            return f.bboxMax.x - f.bboxMin.x <= 230f && f.bboxMax.y - f.bboxMin.y <= 190f;
        }), "All worn hat frames fit the corrected accessory size envelope");
        var animReader = new FastReader(File.ReadAllBytes(Path.Combine(folder, "christmashat_anim.bytes")));
        KGlobalAnimParser.ParseAnimData(data, new HashedString(ChristmasHat.Anim), animReader, hatData);
        var ui = hatBuild.GetSymbol("ui").GetFrame(0, data);
        var front = symbol.GetFrame(0, data);
        expect(animReader.IsFinished && hatData.animCount == 1 && data.anims[0].name == "ui"
            && ui.buildImageIdx == front.buildImageIdx
            && Math.Min(ui.uvMin.x, ui.uvMax.x) <= Math.Min(front.uvMin.x, front.uvMax.x)
            && Math.Max(ui.uvMin.x, ui.uvMax.x) >= Math.Max(front.uvMin.x, front.uvMax.x)
            && Math.Min(ui.uvMin.y, ui.uvMax.y) <= Math.Min(front.uvMin.y, front.uvMax.y)
            && Math.Max(ui.uvMin.y, ui.uvMax.y) >= Math.Max(front.uvMin.y, front.uvMax.y),
            "Native hat menu animation contains the approved front view with transparent margins");
        expect(ui.bboxMax.x - ui.bboxMin.x == 256f && ui.bboxMax.y - ui.bboxMin.y == 256f
            && Math.Abs(Math.Abs(ui.uvMax.x - ui.uvMin.x) * 1312f
                - Math.Abs(ui.uvMax.y - ui.uvMin.y) * 1199f) < 0.01f,
            "Menu icon uses the native square 256-unit canvas instead of the tight worn-sprite rectangle");

        // Substitute only Unity asset allocation and the unrelated database initialization.
        hatFile = Uninitialized<KAnimFile>();
        AccessTools.Field(typeof(KAnimFile), "_batchTag").SetValue(hatFile, new HashedString("christmashat-test"));
        hatIcon = Uninitialized<Sprite>();
        harmony.Patch(AccessTools.Method(typeof(Assets), nameof(Assets.GetAnim)),
            prefix: new HarmonyMethod(typeof(ChristmasHatTests), nameof(GetAnim)));
        harmony.Patch(AccessTools.Method(typeof(KAnimFile), nameof(KAnimFile.GetData)),
            prefix: new HarmonyMethod(typeof(ChristmasHatTests), nameof(GetData)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(KAnimFileData), "build"),
            prefix: new HarmonyMethod(typeof(ChristmasHatTests), nameof(GetBuild)));
        harmony.Patch(AccessTools.Method(typeof(Def), nameof(Def.GetUISpriteFromMultiObjectAnim)),
            prefix: new HarmonyMethod(typeof(ChristmasHatTests), nameof(GetIcon)));
        harmony.Patch(AccessTools.Method(typeof(Db), nameof(Db.Initialize)),
            prefix: new HarmonyMethod(typeof(ChristmasHatTests), nameof(SkipUnity)));
        var db = Uninitialized<Db>();
        db.effects = new ResourceSet<Klei.AI.Effect>("Effects", null);
        db.Accessories = new Database.Accessories(null);
        db.AccessorySlots = Uninitialized<Database.AccessorySlots>();
        var slot = Uninitialized<AccessorySlot>();
        AccessTools.Field(typeof(AccessorySlot), "<accessories>k__BackingField").SetValue(slot, new List<Accessory>());
        AccessTools.Field(typeof(AccessorySlot), "<targetSymbolId>k__BackingField").SetValue(slot, new KAnimHashedString("snapto_hat"));
        AccessTools.Field(typeof(AccessorySlot), "<overrideLayer>k__BackingField").SetValue(slot, 4);
        db.AccessorySlots.Hat = slot;
        var original = new Accessory("hat_role_test", db.Accessories, slot, new HashedString("original"), symbol);
        slot.accessories.Add(original);
        Assets.Sprites = new Dictionary<HashedString, Sprite>();
        db.Initialize();
        db.Initialize();
        var hat = slot.Lookup(ChristmasHat.ID);
        expect(hat != null && slot.accessories.Count == 2 && ReferenceEquals(slot.Lookup("hat_role_test"), original)
            && ReferenceEquals(db.Accessories.Get(ChristmasHat.ID), hat),
            "Database initialization registers one persistent hat accessory and retains occupational hats");
        expect(ReferenceEquals(hat.symbol, symbol) && ReferenceEquals(hat.animFile, hatFile)
            && hat.slot.overrideLayer == 4 && hat.slot.targetSymbolId == new KAnimHashedString("snapto_hat")
            && ReferenceEquals(Assets.Sprites[ChristmasHat.ID], hatIcon),
            "Hat uses the native attachment slot, override layer, parsed symbol and menu icon");

        var resume = Uninitialized<MinionResume>();
        resume.MasteryBySkillID = new Dictionary<string, bool>();
        AccessTools.Field(typeof(MinionResume), "AdditionalHats").SetValue(resume, new List<MinionResume.HatInfo>());
        AccessTools.Field(typeof(MinionResume), "ownedHats").SetValue(resume,
            new Dictionary<string, bool> { { "hat_role_test", true } });
        // Run the localization hook and the real patched list/ownership methods.
        AccessTools.Method(typeof(Gingerbread.Mod).Assembly.GetType("Gingerbread.ChristmasHatStrings"), "Register").Invoke(null, null);
        expect(resume.OwnsHat(ChristmasHat.ID) && resume.GetAllHats().Single().Source == "Christmas Hat"
            && resume.MasteryBySkillID.Count == 0,
            "An unskilled duplicant can select the localized Christmas hat without gaining skills");
        resume.AddAdditionalHat("Existing hat", "hat_role_test");
        resume.AddAdditionalHat("Already listed", ChristmasHat.ID);
        expect(resume.GetAllHats().Count(h => h.Hat == ChristmasHat.ID) == 1
            && resume.GetAllHats().Any(h => h.Hat == "hat_role_test")
            && resume.OwnsHat("hat_role_test") && !resume.OwnsHat("hat_unearned"),
            "Hat list avoids duplicates and preserves other hats and their ownership rules");
        resume.SetHats(ChristmasHat.ID, "hat_role_test");
        expect(resume.CurrentHat == ChristmasHat.ID && resume.TargetHat == "hat_role_test",
            "Native persisted current/target hat fields accept switching back to an occupational hat");
        return db;
    }
}
