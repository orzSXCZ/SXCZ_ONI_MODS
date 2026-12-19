using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Dict = System.Collections.Generic.Dictionary<string, object>;

internal static class Setup
{
    private const string Id = "RocketSurvivors";
    private const string Dlc = "EXPANSION1_ID";
    private const string Title = "火箭幸存者 | Rocket Survivors";
    private static readonly string[] Files = {
        "mod.yaml", "mod_info.yaml", Id + ".dll", "translations/zh.po"
    };

    [STAThread]
    private static void Main()
    {
        try
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (String.IsNullOrEmpty(documents)) throw new IOException("无法定位文档目录。");
            string mods = Path.Combine(documents, @"Klei\OxygenNotIncluded\mods");
            bool enabled = Install(mods);
            string message = enabled
                ? "已安装并为《眼冒金星！》启用火箭幸存者。新建殖民地，照常选人即可。"
                : "四个运行文件已安装。请在游戏的模组菜单里启用 Rocket Survivors 并重启。";
            if (MessageBox.Show(message + "\n\n现在通过 Steam 启动《缺氧》吗？", Title,
                MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                try { Process.Start("steam://rungameid/457140"); }
                catch { MessageBox.Show("请从 Steam 启动《缺氧》。", Title); }
            }
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static void CheckClosed()
    {
        if (Process.GetProcessesByName("OxygenNotIncluded").Length > 0)
            throw new IOException("请先退出《缺氧》，然后重新打开安装程序。");
    }

    private static void CheckPath(string path)
    {
        if ((Directory.Exists(path) || File.Exists(path)) &&
            (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("遇到链接，已停止安装。\n" + path);
    }

    internal static bool Install(string mods)
    {
        CheckClosed();
        if (!Directory.Exists(mods)) throw new IOException("未找到缺氧的模组目录。\n" + mods);
        string local = Path.Combine(mods, "Local");
        string target = Path.Combine(local, Id);
        CheckPath(mods);
        CheckPath(local);
        CheckPath(target);
        CheckPath(Path.Combine(target, "translations"));
        var payload = new Dictionary<string, byte[]>();
        using (var zip = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload")))
        {
            foreach (string file in Files)
            {
                using (var buffer = new MemoryStream())
                using (var source = zip.GetEntry(Id + "/" + file).Open())
                {
                    source.CopyTo(buffer);
                    payload.Add(file, buffer.ToArray());
                }
                string destination = Path.Combine(target, file);
                CheckPath(destination);
                if (File.Exists(destination) && !File.ReadAllBytes(destination).SequenceEqual(payload[file]))
                    throw new IOException("检测到其他版本，已保留现有文件。\n" + destination);
            }
        }
        Directory.CreateDirectory(Path.Combine(target, "translations"));
        foreach (string file in Files)
        {
            string path = Path.Combine(target, file);
            if (!File.Exists(path))
                using (var stream = File.Open(path, FileMode.CreateNew, FileAccess.Write))
                    stream.Write(payload[file], 0, payload[file].Length);
            if (!File.ReadAllBytes(path).SequenceEqual(payload[file])) throw new IOException("文件校验失败。\n" + file);
        }
        try { return Enable(Path.Combine(mods, "mods.json")); }
        catch (Exception ex) { Debug.WriteLine(ex); return false; }
    }

    // KMod.Local uses the directory name's Unity Mono string hash for the label version.
    internal static int LocalVersion(string name)
    {
        unchecked
        {
            int a = 5381, b = 5381;
            for (int i = 0; i < name.Length; i += 2)
            {
                a = (a * 33) ^ name[i];
                if (i + 1 < name.Length) b = (b * 33) ^ name[i + 1];
            }
            return a + b * 1566083941;
        }
    }

    private static bool Enable(string path)
    {
        if (!File.Exists(path)) return false;
        CheckPath(path);
        var json = new JavaScriptSerializer();
        string before = File.ReadAllText(path, new UTF8Encoding(false, true));
        var data = (Dict)json.DeserializeObject(before);
        if ((int)data["version"] != 1 || (bool)data["mod_load_in_progress"]) return false;
        var mods = (object[])data["mods"];
        foreach (Dict mod in mods)
        {
            var label = (Dict)mod["label"];
            if ((string)label["id"] != Id && (!mod.ContainsKey("staticID") || (string)mod["staticID"] != Id)) continue;
            return (int)label["distribution_platform"] == 0 && (string)label["id"] == Id &&
                (int)mod["status"] == 1 && ((object[])mod["enabledForDlc"]).Contains(Dlc);
        }
        var entry = new {
            label = new { distribution_platform = 0, id = Id, title = "Rocket Survivors", version = LocalVersion(Id) },
            status = 1, enabled = false, enabledForDlc = new[] { Dlc }, crash_count = 0,
            reinstall_path = (string)null, staticID = Id
        };
        // Insert one new record. Keep the rest of the file, including load order, verbatim.
        int end = before.LastIndexOf(']');
        while (end > 0 && Char.IsWhiteSpace(before[end - 1])) end--;
        string lineBreak = before.Contains("\r\n") ? "\r\n" : "\n";
        string after = before.Insert(end, (mods.Length == 0 ? "" : ",") + lineBreak + "    " + json.Serialize(entry));
        data["mods"] = mods.Concat(new object[] { entry }).ToArray();
        if (json.Serialize(json.DeserializeObject(after)) != json.Serialize(data)) return false;
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, after, new UTF8Encoding(false));
            CheckClosed();
            if (File.ReadAllText(path) != before) return false;
            File.Replace(temp, path, null);
            return true;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
