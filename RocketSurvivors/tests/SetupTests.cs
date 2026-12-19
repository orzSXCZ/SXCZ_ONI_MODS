using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using Dict = System.Collections.Generic.Dictionary<string, object>;

internal static class SetupTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Main(string[] args)
    {
        var project = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')).FullName;
        var setup = Assembly.LoadFile(Path.Combine(project, "RocketSurvivors-Setup.exe")).GetType("Setup", true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var hash = setup.GetMethod("LocalVersion", flags);
        Require((int)hash.Invoke(null, new object[]{"Vacuumer"}) == -1919208250, "Unity version hash");
        string stage = Path.Combine(project, "test-output", "SetupTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        string path = Path.Combine(stage, "mods.json");
        string target = Path.Combine(stage, "Local", "RocketSurvivors");
        string dist = Path.Combine(project, "dist", "RocketSurvivors");
        Func<bool> install = () => (bool)setup.GetMethod("Install", flags).Invoke(null, new object[]{stage});
        try
        {
            string before = args.Length == 0
                ? "{\"version\":1,\"mods\":[{\"label\":{\"id\":\"other\"},\"staticID\":\"other\"}],\"mod_load_in_progress\":false}"
                : File.ReadAllText(args[0]);
            File.WriteAllText(path, before);
            Require(install(), "Not enabled");
            string after = File.ReadAllText(path);
            Require(after.StartsWith(before.Substring(0, before.LastIndexOf(']')).TrimEnd()), "Existing entries changed");
            var json = new JavaScriptSerializer();
            var original = (object[])((Dict)json.DeserializeObject(before))["mods"];
            var mods = (object[])((Dict)json.DeserializeObject(after))["mods"];
            Require(mods.Length == original.Length + 1, "Unexpected entry count");
            Require(json.Serialize(original) == json.Serialize(mods.Take(original.Length).ToArray()), "Changed existing mod");
            var added = (Dict)mods.Last();
            var label = (Dict)added["label"];
            Require((string)label["id"] == "RocketSurvivors" && (int)label["version"] == 832794911, "Label");
            Require((int)added["status"] == 1 && (int)label["distribution_platform"] == 0, "Installed local mod");
            Require((string)((object[])added["enabledForDlc"]).Single() == "EXPANSION1_ID", "DLC");
            Require(install() && File.ReadAllText(path) == after, "Duplicate install");
            string[] files = Directory.GetFiles(target, "*", SearchOption.AllDirectories);
            Require(files.Length == 4, "Runtime manifest");
            foreach (string file in files)
            {
                var src = Path.Combine(dist, file.Substring(target.Length + 1));
                Require(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(src)), "File mismatch");
            }
            Console.WriteLine("PASS Setup.exe: 4 files, DLC enabled, repeated install, " + original.Length + " prior entries unchanged");
            foreach (var locked in new[] { "invalid", "{\"version\":1,\"mods\":[],\"mod_load_in_progress\":true}" })
            {
                File.WriteAllText(path, locked);
                Require(!install() && File.ReadAllText(path) == locked, "Changed protected config");
            }
            Console.WriteLine("PASS Setup.exe: preserved unreadable and interrupted mod lists");
        }
        finally
        {
            // Remove only our test copy and the four files in this run's private staging directory.
            File.Delete(path);
            foreach (string name in new[]{"mod.yaml","mod_info.yaml","RocketSurvivors.dll","translations/zh.po"})
                File.Delete(Path.Combine(target, name));
            foreach (string dir in new[]{Path.Combine(target, "translations"),target,Path.Combine(stage,"Local"),stage})
                if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
    }
}
