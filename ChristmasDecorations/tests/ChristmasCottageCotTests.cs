using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Gingerbread;

internal static class ChristmasCottageCotTests
{
    internal static void Run(string mod, Action<bool, string> expect)
    {
        var collection = new BlueprintCollection();
        var provider = new Blueprints_Default { blueprintCollection = collection };
        provider.SetupBuildingFacades();
        provider.SetupBuildingFacades();
        var info = collection.buildingFacades.Single(item => item.id == ChristmasCottageCot.ID);
        expect(info.prefabId == BedConfig.ID && info.animFile == ChristmasCottageCot.Anim,
            "Christmas Cottage Cot is a distinct skin for the native two-cell Bed");
        expect(info.name == "Christmas Cottage Cot" && !string.IsNullOrEmpty(info.desc),
            "Christmas Cottage Cot resolves its localized blueprint strings");
        expect(info.workables == null && info.data == null,
            "Cot skin retains native sleeping interactions and building behavior");
        var previous = AccessTools.Field(typeof(Blueprints), "instance").GetValue(null);
        AccessTools.Field(typeof(Blueprints), "instance").SetValue(null, new Blueprints { all = collection });
        var facades = new Database.BuildingFacades(null);
        AccessTools.Field(typeof(Blueprints), "instance").SetValue(null, previous);
        var facade = facades.Get(ChristmasCottageCot.ID);
        expect(facade.IsUnlocked() && !facade.IsOwnableOnServer()
            && facade.GetRequiredDlcIds() == null && facade.GetForbiddenDlcIds() == null,
            "Christmas Cottage Cot is locally unlocked without DLC or a server-owned item");
        var permits = InventoryOrganization.subcategoryIdToPermitIdsMap[
            InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT];
        expect(permits.Count(id => id == ChristmasCottageCot.ID) == 1 && permits.Contains("Bed_stringlights") && permits.Contains(ChristmasCot.ID)
            && InventoryOrganization.GetPermitSubcategory(facade)
                == InventoryOrganization.PermitSubcategories.BUILDINGS_BED_COT,
            "Cot appears once in the native cot category alongside existing skins");

        var group = new KBatchGroupData(new HashedString("christmascottagecot-test"));
        var file = new KAnimFileData(ChristmasCottageCot.Anim);
        string directory = Path.Combine(mod, "anim", "assets", "christmascottagecot");
        var reader = new FastReader(File.ReadAllBytes(Path.Combine(directory, "christmascottagecot_build.bytes")));
        int buildIndex = KGlobalAnimParser.ParseBuildData(group, new KAnimHashedString(ChristmasCottageCot.Anim),
            reader, new List<UnityEngine.Texture2D> { null, null });
        expect(reader.IsFinished && buildIndex == 0 && group.GetSymbolCount() == 3,
            "Native BILD parser accepts cottage body, placement and menu symbols");
        KGlobalAnimParser.PostParse(group);
        reader = new FastReader(File.ReadAllBytes(Path.Combine(directory, "christmascottagecot_anim.bytes")));
        KGlobalAnimParser.ParseAnimData(group, new HashedString(ChristmasCottageCot.Anim), reader, file);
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
        var body = group.GetSymbol(0);
        expect(body.hash == new KAnimHashedString("body")
            && (body.flags & (int)KAnim.SymbolFlags.FG) == 0,
            "Cottage retains the native complete-bed layer behind the sleeping duplicant");
        int[] lengths = { 3, 22, 56, 23, 4, 4 };
        expect(names.Select((name, index) => group.anims.Single(anim => anim.name == name).numFrames == lengths[index]).All(value => value),
            "Cot preserves native idle, sleep-entry, breathing-loop and exit frame counts");
        var source = Path.GetFullPath(Path.Combine(mod, "..", "..", "art", "christmascottagecot-original.png"));
        expect(File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(Path.Combine(directory, "christmascottagecot_0.png"))),
            "Installed cot texture is byte-identical to the bold-ink artwork");
        var bodyFrame = frames[body.firstFrameIdx];
        var placeFrame = frames[group.GetSymbol(1).firstFrameIdx];
        expect(placeFrame.buildImageIdx == 1 && bodyFrame.buildImageIdx == 0
            && placeFrame.bboxMin == bodyFrame.bboxMin && placeFrame.bboxMax == bodyFrame.bboxMax
            && placeFrame.uvMin == bodyFrame.uvMin && placeFrame.uvMax == bodyFrame.uvMax,
            "Cottage placement uses a separate outline texture with identical canvas registration");
        var placementSource = Path.Combine(Path.GetDirectoryName(source), "christmascottagecot-place.png");
        expect(File.ReadAllBytes(placementSource).SequenceEqual(File.ReadAllBytes(Path.Combine(directory, "christmascottagecot_1.png"))),
            "Installed cottage placement texture preserves the white outline source PNG");
    }
}
