using System;

namespace TabbedWindow.WinForms.Example;

internal static class Program
{
    private const string AppName = "TabbedWindow.WinForms.Example";

    [STAThread]
    private static void Main(string[] args)
    {
        if (!SingleInstance.TryStart(AppName, args, out var instance))
            return;   // the running one has the arguments now

        using (instance)
        {
            var store = new JsonSettingsStore<ExampleSettings>(AppName);
            TabbedApplication.Run(() => new MainForm(store, instance), store.Load().Theme);
        }
    }
}
