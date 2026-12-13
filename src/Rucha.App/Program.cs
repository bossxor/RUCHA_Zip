namespace Rucha.App;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        string? openPath = null;
        string? mode = null;
        var paths = new List<string>();

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (a is "--encrypt" or "--compress" or "--decrypt"
                or "--extract-here" or "--extract-smart")
            {
                mode = a;
                continue;
            }
            if (File.Exists(a) || Directory.Exists(a))
                paths.Add(a);
        }

        if (mode is null && paths.Count == 1)
            openPath = paths[0];

        Application.Run(new MainForm(openPath, mode, paths));
    }
}
