using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Gingerbread;

internal static class ChristmasCotTests
{
    internal static void Run(string mod, Action<bool, string> expect)
    {
        var collection = new BlueprintCollection();
        var provider = new Blueprints_Default { blueprintCollection = collection };
        provider.SetupBuildingFacades();
        provider.SetupBuildingFacades();
        var info = collection.buildingFacades.Single(item => item.id == ChristmasCot.ID);
        expect(info.prefabId == BedConfig.ID && info.animFile == ChristmasCot.Anim,
            "Christmas Good Job Cot is a distinct skin for the native two-cell Bed");
        expect(info.name == "Christmas Good Job Cot" && !string.IsNullOrEmpty(info.desc),
            "Christmas Good Job Cot resolves its localized blueprint strings");
        expect(info.workables == null && info.data == null,
            "Cot skin retains native sleeping interactions and building behavior");
        var previous = AccessTools.Field(typeof(Blueprints), "instance").GetValue(null);
        AccessTools.Field(typeof(Blueprints), "instance").SetValue(null, new Blueprints { all = collection });
        var facades = new Database.BuildingFacades(null);
        AccessTools.Field(typeof(Blueprints), "instance").SetValue(null, previous);
        var facade = facades.Get(ChristmasCot.ID);
        expect(facade.IsUnlocked() && !facade.IsOwnableOnServer()
            && facade.GetRequiredDlcIds() == null && facade.GetForbiddenDlcIds() == null,
            "Christmas Good Job Cot is locally unlocked without DLC or a server-owned item");
        var permits = InventoryOrganization.subcategoryIdToPermitIdsMap[
            InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT];
        expect(permits.Count(id => id == ChristmasCot.ID) == 1 && permits.Contains("Bed_stringlights")
            && InventoryOrganization.GetPermitSubcategory(facade)
                == InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT,
            "Cot appears once in the native cot category alongside existing skins");

        var group = new KBatchGroupData(new HashedString("christmascot-test"));
        var file = new KAnimFileData(ChristmasCot.Anim);
        string directory = Path.Combine(mod, "anim", "assets", "christmascot");
        var reader = new FastReader(File.ReadAllBytes(Path.Combine(directory, "christmascot_build.bytes")));
        int buildIndex = KGlobalAnimParser.ParseBuildData(group, new KAnimHashedString(ChristmasCot.Anim),
            reader, new List<UnityEngine.Texture2D> { null, null });
        expect(reader.IsFinished && buildIndex == 0 && group.GetSymbolCount() == 5,
            "Native BILD parser accepts the cot and one reusable hermit halo symbol");
        KGlobalAnimParser.PostParse(group);
        reader = new FastReader(File.ReadAllBytes(Path.Combine(directory, "christmascot_anim.bytes")));
        KGlobalAnimParser.ParseAnimData(group, new HashedString(ChristmasCot.Anim), reader, file);
        expect(reader.IsFinished && file.animCount == 6,
            "Native ANIM parser accepts the complete six-state cot resource");
        string[] names = { "off", "working_pre", "working_loop", "working_pst", "place", "ui" };
        expect(names.All(name => group.anims.Any(anim => anim.name == name)),
            "Cot provides idle, entry, sleep, exit, placement and menu states");
        var frames = group.symbolFrameInstances;
        // The native parser converts texture V coordinates to bottom-up UVs.
        expect(frames.All(frame => frame.uvMin.x >= 0 && frame.uvMax.y >= 0
            && frame.uvMax.x <= 1 && frame.uvMin.y <= 1
            && frame.uvMax.x > frame.uvMin.x && frame.uvMin.y > frame.uvMax.y),
            "Every cot symbol references a valid rectangle of its installed texture");
        var foreground = group.GetSymbol(1);
        expect(foreground.hash == new KAnimHashedString("frame_fg")
            && (foreground.flags & (int)KAnim.SymbolFlags.FG) != 0,
            "Native foreground flag places the front frame ahead of the sleeping duplicant");
        int[] lengths = { 3, 22, 56, 23, 4, 4 };
        expect(names.Select((name, index) => group.anims.Single(anim => anim.name == name).numFrames == lengths[index]).All(value => value),
            "Cot preserves native idle, sleep-entry, breathing-loop and exit frame counts");
        var haloHash = new KAnimHashedString("hermit_bulb_halo");
        var baseline = group.frameElements.Where(element => element.symbol == haloHash).Take(16).ToArray();
        expect(baseline.Length == 16 && baseline.All(element => element.frame == 2
            && Math.Abs(element.multAlpha - 0.75f) < 0.0001f)
            && group.animFrames.Where(frame => frame.numElements > 1).All(frame =>
                group.frameElements.Skip(frame.firstElementIdx).Take(frame.numElements)
                    .Where(element => element.symbol == haloHash)
                    .Select((element, index) => element.frame == baseline[index].frame
                        && element.multAlpha == baseline[index].multAlpha
                        && element.transform.Equals(baseline[index].transform)).Count(value => value) == 16),
            "All world poses retain sixteen fixed halo positions, sizes and alpha without flicker frames");
        expect((group.GetSymbol(4).flags & (int)KAnim.SymbolFlags.Bloom) == 0,
            "Hermit halos use the native soft sprite instead of whole-bulb Bloom overlays");
        var source = Path.GetFullPath(Path.Combine(mod, "..", "..", "art", "christmascot-original.png"));
        expect(File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(Path.Combine(directory, "christmascot_0.png"))),
            "Installed cot texture is byte-identical to the thin native-proportion cot");
        var bodyFrame = frames[group.GetSymbol(0).firstFrameIdx];
        var placeFrame = frames[group.GetSymbol(2).firstFrameIdx];
        expect(placeFrame.buildImageIdx == 1 && bodyFrame.buildImageIdx == 0
            && placeFrame.bboxMin == bodyFrame.bboxMin && placeFrame.bboxMax == bodyFrame.bboxMax
            && placeFrame.uvMin == bodyFrame.uvMin && placeFrame.uvMax == bodyFrame.uvMax,
            "Cot placement uses its own outline texture at the completed cot's size and position");
        var placementSource = Path.Combine(Path.GetDirectoryName(source), "christmascot-place.png");
        expect(File.ReadAllBytes(placementSource).SequenceEqual(File.ReadAllBytes(Path.Combine(directory, "christmascot_1.png"))),
            "Installed placement texture preserves the generated white outline PNG");

        var facadeChange = AccessTools.Method(typeof(BuildingFacade), "ChangeBuilding");
        expect(Harmony.GetPatchInfo(facadeChange).Postfixes.Any(patch =>
            patch.PatchMethod.DeclaringType.FullName == "Gingerbread.ChristmasCotGlowPatch"),
            "Native halo binding is hooked into facade selection, load restoration and reset");
    }
}
