using System.Globalization;

namespace TabbedWindow.WinForms;

/// <summary>The texts of the dialogs and menus: Dutch when the user interface is, otherwise English.</summary>
internal static class UiText
{
    private static bool Dutch => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl";

    public static string Ok => "OK";
    public static string Cancel => Dutch ? "Annuleren" : "Cancel";
    public static string Yes => Dutch ? "&Ja" : "&Yes";
    public static string No => Dutch ? "&Nee" : "&No";
    public static string Abort => Dutch ? "&Afbreken" : "&Abort";
    public static string Retry => Dutch ? "&Opnieuw" : "&Retry";
    public static string Ignore => Dutch ? "&Negeren" : "&Ignore";
    public static string TryAgain => Dutch ? "&Opnieuw" : "&Try again";
    public static string Continue => Dutch ? "&Doorgaan" : "&Continue";
    public static string Help => "Help";

    public static string Theme => Dutch ? "Thema" : "Theme";
    public static string ThemeSystem => Dutch ? "Systeem" : "System";
    public static string ThemeLight => Dutch ? "Licht" : "Light";
    public static string ThemeDark => Dutch ? "Donker" : "Dark";
    public static string RestartForTheme => Dutch
        ? "Het nieuwe thema is zichtbaar nadat de app opnieuw is gestart."
        : "The new theme takes effect after the app has been restarted.";

    public static string RecentFiles => Dutch ? "Recente bestanden" : "Recent files";
    public static string ClearList => Dutch ? "Lijst wissen" : "Clear list";
    public static string RemoveMissing(string path) => Dutch
        ? $"{path} bestaat niet meer.\n\nUit de lijst verwijderen?"
        : $"{path} no longer exists.\n\nRemove it from the list?";

    public static string UnexpectedError => Dutch ? "Onverwachte fout" : "Unexpected error";
    public static string AppCloses => Dutch ? "De app wordt afgesloten." : "The app will close.";
}
