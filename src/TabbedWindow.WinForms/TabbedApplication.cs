using System;
using System.Threading;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>Starts an application with everything that has to be set before its first window.</summary>
public static class TabbedApplication
{
    private static bool _showingError;

    /// <summary>
    /// Sets the DPI mode (PerMonitorV2), visual styles and the colours, creates the main window and runs
    /// until it closes. Unexpected errors are shown; after one in an event handler the application goes on.
    /// Call it first thing in <c>Main</c>, instead of <c>ApplicationConfiguration.Initialize</c>.
    /// </summary>
    /// <param name="createMainForm">Creates the main window; a window created earlier has the wrong colours.</param>
    /// <param name="theme">The colours.</param>
    public static void Run(Func<Form> createMainForm, AppTheme theme = AppTheme.System)
    {
        ArgumentNullException.ThrowIfNull(createMainForm);

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#pragma warning disable SYSLIB5002 // SetColorMode is marked experimental
        Application.SetColorMode(ToColorMode(theme));
#pragma warning restore SYSLIB5002

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowThreadException(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowFatalError(e.ExceptionObject);

        Application.Run(createMainForm());
    }

    internal static SystemColorMode ToColorMode(AppTheme theme) => theme switch
    {
        AppTheme.Light => SystemColorMode.Classic,
        AppTheme.Dark => SystemColorMode.Dark,
        _ => SystemColorMode.System,
    };

    private static void ShowThreadException(Exception exception)
    {
        // An error while painting comes back as long as the message is open.
        if (_showingError)
            return;
        _showingError = true;
        try
        {
            ThemedMessageBox.Show(Describe(exception), UiText.UnexpectedError, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _showingError = false;
        }
    }

    /// <summary>The process ends after this. The error may come from any thread, so the message gets its own.</summary>
    private static void ShowFatalError(object error)
    {
        var text = $"{(error is Exception exception ? Describe(exception) : error)}\n\n{UiText.AppCloses}";
        var thread = new Thread(() => ThemedMessageBox.ShowErrorWithoutOwner(text, UiText.UnexpectedError));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
    }

    private static string Describe(Exception exception) => $"{exception.Message}\n\n{exception.GetType().FullName}";
}
