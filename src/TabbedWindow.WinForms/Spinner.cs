namespace TabbedWindow.WinForms;

/// <summary>Animations of a few characters, one character a frame; taken from CleanSol.</summary>
public static class Spinner
{
    private static int _currentSpinner = 0;

    // From https://github.com/sindresorhus/cli-spinners
    private static string[] _spinners = [
        "⠁⠂⠄⡀⡈⡐⡠⣀⣁⣂⣄⣌⣔⣤⣥⣦⣮⣶⣷⣿⡿⠿⢟⠟⡛⠛⠫⢋⠋⠍⡉⠉⠑⠡⢁",   // sand
        "⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏",   // dots1
        "⣾⣽⣻⢿⡿⣟⣯⣷",     // dots2
        "⠋⠙⠚⠞⠖⠦⠴⠲⠳⠓",   // dots3
        "⢹⢺⢼⣸⣇⡧⡗⡏",
        "⣼⣹⢻⠿⡟⣏⣧⣶",
        "⠄⠆⠇⠋⠙⠸⠰⠠⠰⠸⠙⠋⠇⠆",
        "⠋⠙⠚⠒⠂⠂⠒⠲⠴⠦⠖⠒⠐⠐⠒⠓⠋",
        "⠁⠉⠙⠚⠒⠂⠂⠒⠲⠴⠤⠄⠄⠤⠴⠲⠒⠂⠂⠒⠚⠙⠉⠁",
        "⠈⠉⠋⠓⠒⠐⠐⠒⠖⠦⠤⠠⠠⠤⠦⠖⠒⠐⠐⠒⠓⠋⠉⠈",
        "⠁⠁⠉⠙⠚⠒⠂⠂⠒⠲⠴⠤⠄⠄⠤⠠⠠⠤⠦⠖⠒⠐⠐⠒⠓⠋⠉⠈⠈",
        "⢄⢂⢁⡁⡈⡐⡠",
        "⠁⠂⠄⡀⢀⠠⠐⠈",
        "▁▃▄▅▆▇█▇▆▅▄▃",
        "◜◠◝◞◡◟",   // arc
        "◢◣◤◥",   // triangle
        "dqpb",   // dqpb
        "◰◳◲◱",
        "◴◷◶◵",
        "◐◓◑◒",
        "☱☲☴",   // hamburger
        "✶✸✹✺✹✷",   // star
        "◡⊙◠",   // circle
    ];

    public static string Current => _spinners[_currentSpinner];

    public static void NextSpinner()
    {
        _currentSpinner = (_currentSpinner + 1) % _spinners.Length;
    }
}
