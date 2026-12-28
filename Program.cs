using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

public static class Program
{
    [STAThread]
    private static void Main()
    {
        AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }

    private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
    {
        string fileName = new AssemblyName(args.Name).Name + ".dll";
        var asm = Assembly.GetExecutingAssembly();
        foreach (var resName in asm.GetManifestResourceNames())
        {
            if (string.Equals(resName, fileName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetFileName(resName), fileName, StringComparison.OrdinalIgnoreCase))
            {
                using (var s = asm.GetManifestResourceStream(resName))
                {
                    if (s == null)
                    {
                        return null;
                    }
                    var bytes = new byte[s.Length];
                    s.Read(bytes, 0, bytes.Length);
                    return Assembly.Load(bytes);
                }
            }
        }
        return null;
    }
}
