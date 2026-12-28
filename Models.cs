using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

public class FrmThread
{
    public string Id { get; set; }
    public string Url { get; set; }
    public string Title { get; set; }
    public string Author { get; set; }
    public string Prefix { get; set; }
    public long Timestamp { get; set; }
    public string TimeText { get; set; }
    public bool Sticky { get; set; }
    public bool IsNew { get; set; }
}

public class ForumResult
{
    public bool Ok { get; set; }
    public bool Challenge { get; set; }
    public string Error { get; set; }
    public FrmThread[] Items { get; set; }
}

public class SettingsData
{
    public int ForumIntervalSec { get; set; }

    public SettingsData()
    {
        ForumIntervalSec = 7;
    }
}

public static class Diag
{
    private static readonly object Sync = new object();

    public static void Log(string message)
    {
        try
        {
            AppPaths.Ensure();
            lock (Sync)
            {
                File.AppendAllText(Path.Combine(AppPaths.AppData, "diag.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
        }
    }
}

public static class AppPaths
{
    public static string AppData
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ArizonaSwagMonitor"); }
    }

    public static string LocalAppData
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArizonaSwagMonitor"); }
    }

    public static string UserDataFolder
    {
        get { return Path.Combine(LocalAppData, "WebView2UserData"); }
    }

    public static string LoaderDir
    {
        get { return LocalAppData; }
    }

    public static string LoaderDll
    {
        get { return Path.Combine(LocalAppData, "WebView2Loader.dll"); }
    }

    public static string SettingsFile
    {
        get { return Path.Combine(AppData, "settings.json"); }
    }

    public static void Ensure()
    {
        Directory.CreateDirectory(AppData);
        Directory.CreateDirectory(LocalAppData);
        Directory.CreateDirectory(UserDataFolder);
    }

    public static void ExtractLoader()
    {
        var asm = Assembly.GetExecutingAssembly();
        string resName = null;
        foreach (var n in asm.GetManifestResourceNames())
        {
            if (n.EndsWith("WebView2Loader.dll", StringComparison.OrdinalIgnoreCase))
            {
                resName = n;
                break;
            }
        }
        if (resName == null)
        {
            return;
        }
        using (var s = asm.GetManifestResourceStream(resName))
        {
            if (s == null)
            {
                return;
            }
            if (File.Exists(LoaderDll) && new FileInfo(LoaderDll).Length == s.Length)
            {
                return;
            }
            using (var f = File.Create(LoaderDll))
            {
                s.CopyTo(f);
            }
        }
    }
}

public static class SettingsStore
{
    public static SettingsData Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var js = new JavaScriptSerializer();
                var data = js.Deserialize<SettingsData>(File.ReadAllText(AppPaths.SettingsFile, Encoding.UTF8));
                if (data != null)
                {
                    if (data.ForumIntervalSec < 5) data.ForumIntervalSec = 7;
                    if (data.ForumIntervalSec > 60) data.ForumIntervalSec = 60;
                    return data;
                }
            }
        }
        catch
        {
        }
        return new SettingsData();
    }

    public static void Save(SettingsData data)
    {
        try
        {
            AppPaths.Ensure();
            var js = new JavaScriptSerializer();
            File.WriteAllText(AppPaths.SettingsFile, js.Serialize(data), Encoding.UTF8);
        }
        catch
        {
        }
    }
}
