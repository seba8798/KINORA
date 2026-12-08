using System.Windows;
using KINORA.Services;

namespace KINORA;

public partial class App : Application
{
    public App()
    {
        // Sproget følger automatisk Windows' visningssprog.
        // Kun til test: start med "--lang de" (eller en anden sprogkode) for at tvinge et sprog.
        string? forced = null;
        var args = Environment.GetCommandLineArgs();
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i].StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
            {
                forced = args[i][7..];
            }
            else if (args[i].Equals("--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                forced = args[i + 1];
            }
        }

        Loc.Init(forced);
    }
}
