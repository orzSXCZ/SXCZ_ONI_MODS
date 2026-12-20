using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gingerbread;

internal static class ChristmasSnowGlobeTests
{
    internal static void Run(string mod, Action<bool, string> expect)
    {
        var config = new ChristmasSnowGlobeConfig();
        var def = config.CreateBuildingDef();
        expect(def.PrefabID == ChristmasSnowGlobeConfig.ID && def.WidthInCells == 2 && def.HeightInCells == 3
            && def.BuildLocationRule == BuildLocationRule.OnFloor,
            "Snow globe is a discoverable 2 by 3 floor decoration");
        expect(def.Mass.SequenceEqual(new[] { 50f, 2f })
            && def.MaterialCategory.SequenceEqual(new[] { SimHashes.Glass.ToString(), GameTags.BuildingFiber.ToString() }),
            "Snow globe requires 50 kg of glass and 2 units of building fiber");
        expect(def.ConstructionTime == 20f, "Snow globe takes 20 seconds to build");
        expect(def.AlwaysOperational && !def.RequiresPowerInput && def.DefaultAnimState == "off"
            && def.BaseDecor == 30 && def.BaseDecorRadius == 8,
            "Snow globe supplies 30 Decor within eight tiles without power");
        expect(config.GetRequiredDlcIds() == null && config.GetForbiddenDlcIds() == null,
            "Snow globe is available in base game and DLC saves");
        Mod.RegisterPlan();
        Mod.RegisterPlan();
        var plan = TUNING.BUILDINGS.PLANORDER.Find(p => p.category == new HashedString("Furniture"));
        expect(plan.buildingAndSubcategoryData.Count(p => p.Key == ChristmasSnowGlobeConfig.ID) == 1
            && plan.buildingAndSubcategoryData.Single(p => p.Key == ChristmasSnowGlobeConfig.ID).Value == "decor",
            "Snow globe appears once in Furniture decorations");
        expect((string)Strings.Get("STRINGS.BUILDINGS.PREFABS.CHRISTMASSNOWGLOBE.NAME") == "Snow Globe"
            && !string.IsNullOrEmpty(Strings.Get("STRINGS.BUILDINGS.PREFABS.CHRISTMASSNOWGLOBE.EFFECT")),
            "Snow globe menu and effect strings resolve");

        const string id = "christmassnowglobe";
        var data = new KBatchGroupData(new HashedString(id + "-test"));
        var file = new KAnimFileData(ChristmasSnowGlobeConfig.Anim);
        string directory = Path.Combine(mod, "anim", "assets", id);
        var buildReader = new FastReader(File.ReadAllBytes(Path.Combine(directory, id + "_build.bytes")));
        int index = KGlobalAnimParser.ParseBuildData(data, new KAnimHashedString(ChristmasSnowGlobeConfig.Anim),
            buildReader, new List<UnityEngine.Texture2D> { null });
        expect(index == 0 && buildReader.IsFinished && data.GetSymbolCount() == 5,
            "Native parser accepts separate tree, glass, snow, menu and placement symbols");
        KGlobalAnimParser.PostParse(data);
        var animReader = new FastReader(File.ReadAllBytes(Path.Combine(directory, id + "_anim.bytes")));
        KGlobalAnimParser.ParseAnimData(data, new HashedString(ChristmasSnowGlobeConfig.Anim), animReader, file);
        expect(animReader.IsFinished && file.animCount == 3 && file.frameCount == 290 && file.elementCount == 29378
            && new[] { "off", "ui", "place" }.All(state => data.anims.Any(a => a.name == state)),
            "Native parser accepts 288 moving world frames plus static menu and placement clips");
        var world = data.symbolFrameInstances[0];
        var place = data.symbolFrameInstances[2];
        expect(Math.Abs(world.bboxMax.y - world.bboxMin.y - 580.5714f) < .01f
            && Math.Abs(world.bboxMax.x - world.bboxMin.x - 400f) < .01f,
            "Snow globe grows proportionally to two tiles wide and almost three tiles tall");
        expect(world.uvMin != place.uvMin
            && world.bboxMin == place.bboxMin && world.bboxMax == place.bboxMax,
            "White placement preserves the enlarged globe's size and floor alignment");
        var animation = data.anims.Single(a => a.name == "off");
        var frames = data.animFrames.Skip(animation.firstFrameIdx).Take(animation.numFrames).ToArray();
        expect(animation.numFrames == 288 && animation.frameRate == 24f && animation.totalTime == 12f
            && data.maxVisibleSymbols == 102 && frames.All(f => f.numElements == 102),
            "Twelve-second snow animation fits the engine's 120-element drawing limit");
        expect(animation.GetFrameIdx(KAnim.PlayMode.Loop, 1f) == 24
            && animation.GetFrameIdx(KAnim.PlayMode.Loop, 12f) == 0
            && animation.GetFrameIdx(KAnim.PlayMode.Loop, 13f) == 24,
            "Native loop playback advances and restarts after twelve seconds");
        var snowHash = new KAnimHashedString("snow");
        var glassHash = new KAnimHashedString("glass");
        var interiorHash = new KAnimHashedString("interior");
        var first = data.frameElements.Skip(frames[0].firstElementIdx).Take(102).ToArray();
        var later = data.frameElements.Skip(frames[24].firstElementIdx).Take(102).ToArray();
        expect(first.Where(e => e.symbol == snowHash).Zip(later.Where(e => e.symbol == snowHash),
                (a, b) => !a.transform.Equals(b.transform)).All(moved => moved),
            "Every snow pair actually moves between native animation frames");
        expect(frames.All(f => data.frameElements[f.firstElementIdx].symbol == glassHash
            && data.frameElements[f.firstElementIdx + 69].symbol == interiorHash)
            && first[0].transform.Equals(later[0].transform) && first[69].transform.Equals(later[69].transform),
            "Glass stays foremost and the unchanged tree separates front and rear snowfall");
        expect(data.frameElements.Where(e => e.symbol == snowHash).All(e => e.multAlpha >= 0f && e.multAlpha <= 1f)
            && data.frameElements.Where(e => e.symbol == snowHash).Any(e => e.multAlpha < .1f),
            "Snow fades at its entry and exit instead of popping across the glass");
    }
}
