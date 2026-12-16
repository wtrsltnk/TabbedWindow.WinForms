using System;
using System.Linq;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

internal static class Program
{
    public const string LightArgument = "--light";

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Must be set before the first window is created; AppPalette reads it once.
#pragma warning disable SYSLIB5002 // SetColorMode is marked experimental
        Application.SetColorMode(args.Contains(LightArgument) ? SystemColorMode.Classic : SystemColorMode.Dark);
#pragma warning restore SYSLIB5002

        Application.Run(new MainForm());
    }
}
