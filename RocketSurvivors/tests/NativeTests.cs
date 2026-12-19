using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using RocketSurvivors;

internal static class NativeTests
{
    private static string mod, managed;
    private static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        foreach (var folder in new[] {AppDomain.CurrentDomain.BaseDirectory, mod, managed})
        {
            var file = Path.Combine(folder, new AssemblyName(args.Name).Name + ".dll");
            if (File.Exists(file)) return Assembly.LoadFrom(file);
        }
        return null;
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
    }

    public static int Main(string[] args)
    {
        managed = args[0];
        mod = args[1];
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            Run();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static void Run()
    {
        var harmony = new Harmony("RocketSurvivors.offline");
        harmony.PatchAll(typeof(Mod).Assembly);
        Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(WattsonMessage),"OnActivate"))
            .Prefixes.Any(p => p.owner == harmony.Id), "Missing intro prefix");
        Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(NewBaseScreen),"SpawnMinions"))
            .Postfixes.Any(p => p.owner == harmony.Id), "Missing crew postfix");
        Check(Harmony.GetPatchInfo(AccessTools.Method(typeof(Localization),"Initialize"))
            .Postfixes.Any(p => p.owner == harmony.Id), "Missing language postfix");
        Console.WriteLine("PASS All Harmony hooks installed on the native assemblies");
        var g = (Game)FormatterServices.GetUninitializedObject(typeof(Game));
        var other = (Game)FormatterServices.GetUninitializedObject(typeof(Game));
        var armed = AccessTools.Field(typeof(CrewPatch),"armedGame");
        foreach (bool loaded in new[]{true,false})
        foreach (bool expansion in new[]{true,false})
        foreach (bool same in new[]{true,false})
        {
            armed.SetValue(null,g);
            Check(CrewPatch.Take(same ? g : other,loaded,expansion) == (same && !loaded && expansion), "Wrong opening eligibility");
            Check(!CrewPatch.Take(g,false,true), "Repeated opening");
        }
        Console.WriteLine("PASS Single use, game instance, save load and DLC guards");
        var resume = (MinionResume)FormatterServices.GetUninitializedObject(typeof(MinionResume));
        for (int start = 0; start <= 8; start++)
        {
            resume.ForceSetSkillPoints(start);
            Intro.GrantSkills(resume);
            Check(resume.TotalSkillPointsGained == start + 2, "Skill point grant");
        }
        Console.WriteLine("PASS Each starting skill count from 0 to 8 gains two points");
        CheckTerrain();
        CheckPositions();
        CheckLock();
        CheckLanguage();
    }

    private static void CheckTerrain()
    {
        Func<int[],Landing> find = h => Landing.Find(h, 100, 3, h.Length/2);
        Check(find(Enumerable.Repeat(-1,96).ToArray()) == null, "Empty terrain");
        Check(find(Enumerable.Repeat(95,96).ToArray()) == null, "Low ceiling");
        var flat = find(Enumerable.Repeat(60,96).ToArray());
        Check(flat.Center == 48 && flat.Radius == 5, "Flat terrain");
        var cliff = Enumerable.Range(0,96).Select(i => i%2 == 0 ? 40 : 70).ToArray();
        Check(find(cliff) == null, "Sheer cliffs");
        var narrow = Enumerable.Repeat(-1,96).ToArray();
        narrow[36] = 70; narrow[37] = 71; narrow[38] = 70;
        var ridge = find(narrow);
        Check(ridge != null && ridge.Center == 37 && ridge.Radius == 1, "Narrow ridge");
        var rng = new Random(237);
        int valid = 0;
        for (int n=0;n<10000;n++)
        {
            int width = rng.Next(64, 385);
            int count = rng.Next(1,4);
            var heights = new int[width];
            int y = rng.Next(30,85);
            for (int x=0;x<width;x++)
            {
                y = Math.Max(24,Math.Min(95,y+rng.Next(-2,3)));
                heights[x] = rng.Next(8)==0 ? -1 : y;
            }
            var site = Landing.Find(heights,100,count,width/2);
            if (site == null) continue;
            valid++;
            Check(site.Deck + 5 < 100 && site.Deck >= site.Highest + 6, "Deck clearance");
            Check(site.Center - site.Radius >= 0 && site.Center + site.Radius < width,"Boundary");
            int previous = -10;
            for (int i=0;i<count;i++)
            {
                int dx = site.Seat(i,count);
                Check(dx>previous && Math.Abs(dx) <= site.Radius && site.Height(dx) >= 0,"Duplicate or invalid seat");
                previous = dx;
            }
            for(int i=1-site.Radius; i<=site.Radius; i++)
                Check(Math.Abs(site.Height(i)-site.Height(i-1))<=1, "Disconnected site");
        }
        Check(valid>8000, "Too few synthetic landing sites");
        Console.WriteLine("PASS Flat, narrow, obstructed, cliff and 10000 synthetic profiles; valid sites " + valid);
    }

    private static void CheckPositions()
    {
        Grid.WidthInCells = 1024;
        Grid.HeightInCells = 768;
        Grid.CellSizeInMeters = 1f;
        Grid.HalfCellSizeInMeters = 0.5f;
        var world = (WorldContainer)FormatterServices.GetUninitializedObject(typeof(WorldContainer));
        AccessTools.Field(typeof(WorldContainer),"worldOffset").SetValue(world, new Vector2I(480, 220));
        for (int radius = 1; radius <= 5; radius++)
        for (int count = 1; count <= 3; count++)
        {
            var heights = Enumerable.Repeat(-1, 96).ToArray();
            for (int dx=-radius; dx<=radius; dx++) heights[48+dx] = 400 + Math.Abs(dx)%2;
            var landing = Landing.Find(heights, 448, count, 48);
            var surface = new Surface(world, landing, 448);
            Check(surface.X == 528 && landing.Radius == radius, "Wrong world offset");
            for (int dx = -6; dx <= 6; dx++)
            {
                int local = Math.Min(radius, Math.Max(-radius, dx));
                int target = Grid.XYToCell(528+local, heights[48+local]);
                Check(Grid.PosToCell(surface.Spot(dx)) == target, "Supply cell");
            }
            for (int i=0; i<count; i++)
            {
                int local = landing.Seat(i, count);
                int target = Grid.XYToCell(528+local, heights[48+local]);
                Check(Grid.PosToCell(surface.Seat(i,count)) == target, "Crew cell");
            }
        }
        Console.WriteLine("PASS Native Grid positions for crew and supplies in a world with a nonzero offset");
    }

    private sealed class Listener : IInputHandler
    {
        public string handlerName => "Probe";
        public KInputHandler inputHandler {get;set;}
        public int hits;
        public void OnKeyDown(KButtonEvent e) { hits++; }
        public void OnKeyUp(KButtonEvent e) { hits++; }
    }

    private static void CheckLock()
    {
        var gate = new ControlLock();
        var kb = new KInputController(false);
        var pad = new KInputController(true);
        var listener = new Listener();
        KInputHandler.Add(kb,listener,20);
        KInputHandler.Add(pad,listener,20);
        for(int phase=0; phase<3; phase++)
        {
            bool locked = phase==1;
            if (locked)
            {
                gate.Attach(kb);
                gate.Attach(kb);
                kb.inputHandler.TransferHandles(pad.inputHandler);
                gate.Attach(pad);
            }
            if (phase==2) { gate.Release(); gate.Release(); }
            foreach (var device in new[] {kb,pad})
            {
                listener.hits = 0;
                int events = 0;
                foreach (Action act in Enum.GetValues(typeof(Action)))
                {
                    if (act == Action.NumActions) continue;
                    foreach (var kind in new[]{ InputEventType.KeyDown,InputEventType.KeyUp })
                    {
                        var e = new KButtonEvent(device,kind,act);
                        device.inputHandler.HandleEvent(e);
                        Check(e.Consumed == locked, "Input leaked " + act);
                        events++;
                    }
                }
                Check(events > 0 && listener.hits == (locked ? 0 : events), "Wrong delivery count");
                Console.WriteLine("PASS " + (device.IsGamepad ? "Gamepad" : "Keyboard") + " phase " + phase + " delivered " + listener.hits + "/" + events);
            }
        }
    }

    private static void CheckLanguage()
    {
        string dir = Path.Combine(mod,"translations");
        Mod.Loaded = new KMod.Mod {label = new KMod.Label {title="Test"}};
        var field = AccessTools.Field(typeof(Localization),"sLocale");
        foreach (string code in new string[] {null,"zh","en","zh_klei","fr","zh",null})
        {
            field.SetValue(null, code == null ? null : new Localization.Locale(
                Localization.Language.Unspecified, Localization.Direction.LeftToRight, code, ""));
            LanguagePatch.Postfix();
            bool zh = code=="zh" || code=="zh_klei";
            Check(IntroStrings.MOD_TITLE.text == (zh ? "火箭幸存者" : "Rocket Survivors"),"Locale " + code);
            Check(Mod.Loaded.title==IntroStrings.MOD_TITLE.text && Mod.Loaded.description==IntroStrings.MOD_DESCRIPTION.text,"Mod metadata");
            Check(IntroStrings.MOD_DESCRIPTION.text.Contains(zh ? "迫降" : "Spaced Out!"),"Description");
        }
        var partial = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test.po");
        File.WriteAllText(partial,"msgctxt \"RocketSurvivors.IntroStrings.MOD_TITLE\"\nmsgid \"Rocket Survivors\"\nmsgstr \"Alternate title\"\n");
        LanguagePatch.Apply("test",AppDomain.CurrentDomain.BaseDirectory);
        Check(Mod.Loaded.title=="Alternate title" && Mod.Loaded.description.Contains("Spaced Out!"), "Partial catalog");
        Console.WriteLine("PASS Native PO, zh, zh_klei, English, missing and partial languages");
    }
}
