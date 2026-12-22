# TabbedWindow.WinForms

Hoofdvenster voor WinForms-apps (.NET 10): het menu staat in een eigen titelbalk, met daaronder een tabbalk zoals in een browser. Volgt de donkere of lichte modus van de app.

- `TitleBarForm`: basisklasse voor het venster, zonder standaardtitelbalk. Slepen, dubbelklikken, formaat wijzigen en het systeemmenu onder het icoon blijven werken. `RestoreFromMinimized` zet een geminimaliseerd venster terug zoals het was, ook gemaximaliseerd.
- `TitleBar`: icoon, menu en vensterknoppen. `AddRightDropDown` zet een keuzelijst links van de vensterknoppen; `RightStrip` is de strip waar die in staat, of een eigen strip. `ShowSettingsButton` zet een tandwiel naast de minimaliseerknop.
- `TitleBarMenuStrip` en `AppMenuRenderer`: het menu en zijn kleuren.
- `DarkModeTabControl`: tabs met sluitknop, ＋-knop, scrollen en verslepen. Een klik met de middelste muisknop sluit een tab. In lichte modus tekent Windows de tabs en zijn er geen ✕ en ＋, tenzij je `DrawTabsInLightMode` aanzet. Zie [Tabs instellen](#tabs-instellen).
- `IIconTab`: een tabpagina met een icoon links op de tab (donkere modus); de spinner vervangt het zolang de pagina bezig is.
- `IBusyTab`: een tabpagina die bezig is (spinner en gedimde tekst) en toch bruikbaar blijft. Een pagina met `Enabled = false` geldt ook als bezig.
- `ICloseableTab`: een tabpagina die mag weigeren te sluiten, bijvoorbeeld na een vraag aan de gebruiker.
- `IPinnedTab`: een tabpagina die niet dicht kan, zoals een startpagina: geen ✕, en de middelste muisknop doet er niets.
- `IRenamableTab`: een tabpagina die je met dubbelklikken hernoemt. `ICancellableTab`: een tabpagina met een stopknop zolang hij bezig is.
- `TabNavigator`: Ctrl+Tab in kijkvolgorde, en na sluiten terug naar de vorige tab.
- `FlatButton`: een knop zonder rand, ook in donkere modus. `Style` kiest de kleuren: `Field` (standaard), `Toolbar` of `Primary`. Kleuren die je zelf zet via `BackColor`, `ForeColor` en `FlatAppearance` gaan voor; een afgeleide knop kiest met `TextFont` een ander font.
- `ChoiceBox`: een keuzelijst in dezelfde stijl, met vrije hoogte. Vul `Items` en lees `SelectedItem`. `PreferredSize.Height` is de hoogte van een `FlatTextBox` met hetzelfde font.
- `FlatTextBox`: een tekstveld met padding en zonder rand, in dezelfde stijl. `ShowPasswordToggle` zet een oogje in een wachtwoordveld; via `TextBox` kom je bij het tekstvak zelf.
- `ThemedListView`: een lijst met kolommen die zichzelf tekent, ook de kop en de groepskoppen. Zie [Lijsten](#lijsten).
- `ThemedDataGridView`: een grid in de kleuren van de app, met rij- en kophoogtes die de dpi volgen.
- `HelpTabPage`: een tabpagina met een helptekst in markdown. `HelpTabPage.LoadMarkdown` leest die uit een embedded resource.
- `BoxSplitter`: een sleepbalk die de hoogte van het vak erboven verandert, voor vakken onder elkaar in een scrollend paneel.
- `MarkdownView`: alleen-lezen weergave van markdown, met selecteerbare tekst, tabellen, YAML front matter en zoom (Ctrl+muiswiel). Vul `Markdown`; klikken op links en het laden van afbeeldingen regel je zelf via `LinkClicked` en `ImageRequested`.
- `ImageView`: weergave van één afbeelding, ingepast of gezoomd (muiswiel, Ctrl+plus/min, Ctrl+0 inpassen, Ctrl+1 of dubbelklik voor 100%), met slepen om te pannen en GIFs die afspelen. Zie [Afbeeldingen](#afbeeldingen).
- `ChatInputControl`: invoer voor een chat, met een tekstvak dat meegroeit en een verzendknop die een stopknop wordt zolang `Generating` aan staat. Enter verstuurt (`MessageSubmitted`), Shift+Enter begint een nieuwe regel. Met `AllowImages` kun je afbeeldingen toevoegen of plakken.
- `ThemedDialog`: basisklasse voor dialogen, met de kleuren van het hoofdvenster, ook in de titelbalk (Windows 11). Tekstvakken, lijsten en boomweergaven krijgen de kleuren van de app; zet `ThemeChildControls` op `false` als je dat niet wilt.
- `ThemedMessageBox`: `MessageBox` in de kleuren van de app, met dezelfde overloads. `InputDialog` vraagt om één regel tekst, met een controle als je die meegeeft.
- `TabbedApplication`, `AppTheme`, `ThemeMenu`, `SingleInstance`, `JsonSettingsStore<T>`, `RecentFiles` en `RecentFilesMenu`: zie [Opstarten en instellingen](#opstarten-en-instellingen).
- `AppPalette` en `NativeTheme`: de kleuren en het donkere thema voor eigen controls. Voor lijsten en invoervelden zijn er `HeaderBack`, `HeaderFore`, `RowHover`, `RowSelected` (gelijk aan `SelectionBack`), `RowSelectedInactive`, `InputBorder` en `InputFocusBorder`; voor tekst `ErrorFore`, `LinkFore`, `GutterFore`, `SuccessFore`, `WarningFore` en `DangerFore`; `HighlightBack` voor zoektreffers en `SuccessBack` met `SuccessBadgeFore` voor een badge. `NativeTheme.UseDarkScrollBars` maakt de scrollbars van een control donker, `NativeTheme.UseDarkHeaderTheme` maakt de kolomkop van een `ListView` donker.
- `ScintillaTheme` en `SyntaxPalette`: dezelfde kleuren voor een Scintilla-editor, in het aparte package `TabbedWindow.WinForms.Scintilla`.
- `AppMenuRenderer` mag je afleiden, bijvoorbeeld om de uitgeschakelde variant van een icoon zelf te tekenen.

## Installeren

```
dotnet add package TabbedWindow.WinForms
dotnet add package TabbedWindow.WinForms.Scintilla   # alleen voor een Scintilla-editor
```

## Gebruik

Start de app in `Program.cs` met `TabbedApplication.Run`. Die zet de dpi-modus en de kleurmodus vóór het eerste venster; `AppPalette` leest die één keer:

```csharp
TabbedApplication.Run(() => new MainForm(), AppTheme.Dark);
```

Zelf doen kan ook, met `Application.SetColorMode` vóór het eerste venster.

Het venster:

```csharp
using System.Windows.Forms;
using TabbedWindow.WinForms;

public class MainForm : TitleBarForm
{
    private readonly DarkModeTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly TabNavigator _navigator;

    public MainForm()
    {
        Text = "Mijn app";

        var file = new ToolStripMenuItem("File");
        file.DropDownItems.Add("Exit", null, (_, _) => Close());
        var menu = new TitleBarMenuStrip();
        menu.Items.Add(file);
        MainMenuStrip = menu;

        _tabs.TabPages.Add(new TabPage("Tab 1"));
        Controls.Add(_tabs);
        InstallTitleBar(menu);   // na de andere controls

        _navigator = new TabNavigator(_tabs);
        FormClosed += (_, _) => _navigator.Dispose();

        _tabs.NewTabRequested += (_, _) => _tabs.TabPages.Add(new TabPage("Nieuw"));
        _tabs.TabCloseRequested += (_, e) =>
        {
            if (_tabs.TabCount <= 1)
                return;
            _navigator.Remove(e.Page);
            e.Page.Dispose();
        };
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        => _navigator.ProcessKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
}
```

### Tabs instellen

| Eigenschap van `DarkModeTabControl` | Standaard | |
|---|---|---|
| `DrawTabsInLightMode` | `false` | de eigen tabbalk ook in lichte modus, in lichte kleuren |
| `ShowNewTabButton` | `true` | de ＋-knop |
| `ShowCloseButtons` | `true` | de ✕ op de tabs; de middelste muisknop werkt ook zonder |
| `AllowCloseLastTab` | `false` | ook een ✕ als er maar één tab is |
| `AllowReorder` | `true` | tabs verslepen om de volgorde te veranderen |
| `CloseTabsAutomatically` | `false` | de control sluit een tab zelf, na `TabCloseRequested` |
| `SelectAfterClose` | `First` | de tab die actief wordt als de actieve verdwijnt: `First`, `Neighbour` of `Previous` |
| `MinTabWidth` | `160` | minimale breedte, in pixels bij 96 dpi |
| `TabPadding` | `null` | ruimte links en rechts van de tekst, in pixels bij 96 dpi; `null` houdt op elke tab plaats vrij voor icoon en ✕ |
| `HeaderFontIncrease` | `1.5` | hoeveel punten het tabfont groter is dan het vensterfont; mag negatief zijn |
| `ShowToolTips` | `false` | toont `TabPage.ToolTipText` als de muis op een tab staat |

De ✕, de ＋, iconen, de spinner, `MinTabWidth` en `TabPadding` gelden in donkere modus, en in lichte modus alleen met `DrawTabsInLightMode`.

- `AddTab(page, select: false)` voegt een tab toe zonder de selectie te wijzigen en zonder selectie-event. Ook de eerste tab wordt dan niet vanzelf actief: activeer er daarna zelf een.
- `CloseTabAsync(page)` vraagt het eerst aan de pagina (`ICloseableTab`), verwijdert haar, meldt `TabClosed` en ruimt haar op.
- `InvalidateTab(page)` tekent een tab opnieuw nadat `IconGlyph` of `IsBusy` is veranderd. Titel en `Enabled` volgt de control zelf.
- `HeaderHeight` is de hoogte van de tabbalk; `HeaderHeightChanged` meldt een wijziging.

Tabs die de control zelf sluit:

```csharp
var tabs = new DarkModeTabControl
{
    Dock = DockStyle.Fill,
    CloseTabsAutomatically = true,
    SelectAfterClose = TabCloseSelection.Previous,
};

public class NotePage : TabPage, ICloseableTab
{
    public Task<bool> RequestCloseAsync()
        => Task.FromResult(ThemedMessageBox.Show("Sluiten?", Text, MessageBoxButtons.YesNo) == DialogResult.Yes);
}
```

### Titelbalk, markdown en chat

Een keuzelijst rechts in de titelbalk, na `InstallTitleBar`. Het menu wordt bij elke opening opnieuw gevuld:

```csharp
ToolStripDropDownButton button = null!;
button = TitleBar!.AddRightDropDown("Geen", items =>
{
    foreach (var name in new[] { "Geen", "Test", "Productie" })
        items.Add(name, null, (_, _) => button.Text = name);
});
```

Een knop voor de instellingen, links van de minimaliseerknop. Het tandwiel ziet er in elke app hetzelfde uit; wat een klik doet, bepaalt de app:

```csharp
TitleBar!.ShowSettingsButton = true;
TitleBar.SettingsRequested += (_, _) => OpenSettings();
```

Markdown in een tab:

```csharp
var view = new MarkdownView { Dock = DockStyle.Fill, Markdown = "# Titel\n\nTekst met een [link](https://example.com)." };
view.LinkClicked += (_, e) => ThemedMessageBox.Show(e.Target);
page.Controls.Add(view);
```

Lettertype en witruimte stel je in via `Font`, `CodeFontFamily` en `Metrics` (maten in pixels bij 96 dpi). Bijvoorbeeld ruimer, met grote dunne koppen; niveaus zonder eigen waarde volgen de laatste:

```csharp
view.Font = new Font("Segoe UI", 11F);
view.Metrics = new MarkdownViewMetrics
{
    LineSpacing = 1.1f,     // regelafstand, als factor; niet voor koppen en codeblokken
    ListItemSpacing = 4,     // ruimte tussen twee punten van een opsomming
    ListIndent = 28,
    HeadingScales = [2.5f, 1.8f, 1.2f],
    HeadingFonts = [new("Segoe UI Light", Bold: false), new("Segoe UI Light", Bold: false), new("Segoe UI Semibold", Bold: false)],
};
```

Tekst over de volle breedte leest lastig in een breed venster. Met `Fluid = false` wordt hij niet breder dan `Metrics.ContainerWidth` (standaard 800) en staat hij in het midden, zoals `container` en `container-fluid` in Bootstrap:

```csharp
view.Fluid = false;
```

Een chat, met de invoer onder het gesprek:

```csharp
var view = new MarkdownView { Dock = DockStyle.Fill };
var input = new ChatInputControl { Dock = DockStyle.Bottom };   // bepaalt zijn eigen hoogte
input.MessageSubmitted += (_, e) =>
{
    view.Markdown += $"\n\n**Jij:** {e.Text}";
    view.ScrollToEnd();
};
page.Controls.Add(view);
page.Controls.Add(input);
```

### Afbeeldingen

`ImageView` doet zelf geen I/O: de app zet `Image` en blijft daar eigenaar van. Geef het oude beeld pas vrij nadat je een ander of `null` hebt gezet. De pijltjestoetsen vragen via `StepRequested` om de vorige of volgende afbeelding:

```csharp
var view = new ImageView { Dock = DockStyle.Fill };
view.StepRequested += (_, e) => ShowImage(index + e.Direction);
view.ZoomChanged += (_, _) => status.Text = $"{Math.Round(view.Zoom * 100)}%";   // ook bij inpassen
page.Controls.Add(view);

var old = view.Image;
view.Image = Image.FromStream(stream);   // houd de stream open zolang het beeld leeft
old?.Dispose();
```

`Message` zet een regel midden in het vlak, zoals "Laden…" of waarom een bestand niet te tonen is. `FitMode`, `Zoom`, `FitToWindow` en `ZoomToActualSize` sturen de zoom vanuit een menu; `ImageZoom.Steps` zijn de trappen. De kleuren volgen de modus van de app; een eigen variant maak je met `ImageViewColors.Dark with { Background = Color.Black }`. De rekenkern zit in `ImageViewLayout`.

### Lijsten

```csharp
var list = new ThemedListView { Dock = DockStyle.Fill };
list.Columns.Add("Naam", 260);
list.Columns.Add("Status", 120);

var item = list.Items.Add("Rapport");
item.UseItemStyleForSubItems = false;
var status = item.SubItems.Add("Klaar");
status.BackColor = AppPalette.SuccessBack;   // een eigen achtergrond maakt er een pil van
status.ForeColor = AppPalette.SuccessBadgeFore;

list.HighlightText = "rap";                                // markeert zoektreffers
list.ShowBadge(item, "Gekopieerd", TimeSpan.FromSeconds(2));
list.Locked = true;                                        // geen klikken en toetsen, wel scrollen
```

Een rij is 26 pixels hoog (bij 96 dpi), tenzij je zelf een `SmallImageList` zet.

### Dialogen

```csharp
if (ThemedMessageBox.Show(this, "Verwijderen?", "Mijn app", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
    Delete();

var name = InputDialog.Show(this, "Hernoemen", "Nieuwe naam:", oldName,
    validate: text => text.Trim().Length == 0 ? "Vul een naam in." : null);   // null na Cancel
```

De knoppen en menu's van het package zijn Nederlands als `CurrentUICulture` dat is, en anders Engels.

### Opstarten en instellingen

Eén exemplaar van de app, met de instellingen in `%APPDATA%\MijnApp\settings.json`:

```csharp
[STAThread]
static void Main(string[] args)
{
    if (!SingleInstance.TryStart("MijnApp", args, out var instance))
        return;   // de app draait al en heeft de argumenten gekregen

    using (instance)
    {
        var store = new JsonSettingsStore<Settings>("MijnApp");
        TabbedApplication.Run(() => new MainForm(store, instance), store.Load().Theme);
    }
}

public class Settings
{
    public AppTheme Theme { get; set; }
    public WindowPlacement? Placement { get; set; }
    public List<string> RecentFiles { get; set; } = [];
}
```

In het hoofdvenster, een `TitleBarForm`:

```csharp
LoadIconFromResource(typeof(MainForm).Assembly, "MijnApp.App.ico");
RestoreWindowPlacement(store.Load().Placement);   // wacht tot het venster geladen is
FollowSelectedTab(_tabs, "Mijn app");             // titel: "tab - Mijn app"

instance.ArgumentsReceived += (_, e) => OpenFiles(e.Arguments);   // een tweede start
instance.Attach(this);                                            // dit venster komt dan naar voren

var recent = new RecentFiles(store.Load().RecentFiles);
recent.Changed += (_, _) => Save(settings => settings.RecentFiles = [.. recent.Paths]);
file.DropDownItems.Add(RecentFilesMenu.Create(recent, OpenFile));
file.DropDownItems.Add(ThemeMenu.Create(store.Load().Theme, theme => Save(settings => settings.Theme = theme)));

FormClosing += (_, _) => Save(settings => settings.Placement = CaptureWindowPlacement());

void Save(Action<Settings> change)
{
    var settings = store.Load();   // een kopie
    change(settings);
    store.Save(settings);
}
```

- `TabbedApplication.Run` toont onverwachte fouten in een `ThemedMessageBox`.
- Is `settings.json` onleesbaar, dan geeft `Load` de standaardwaarden en staat de reden in `ReadError`. Het bestand blijft staan tot de volgende `Save`.
- Een nieuw thema geldt pas na een herstart; `ThemeMenu` meldt dat.

### Scintilla

Met het package `TabbedWindow.WinForms.Scintilla`:

```csharp
var editor = new Scintilla { Dock = DockStyle.Fill, LexerName = "cpp" };
ScintillaTheme.Apply(editor);   // eerst: dit zet alle stijlen terug
editor.Styles[Style.Cpp.Word].ForeColor = SyntaxPalette.Keyword;
editor.Styles[Style.Cpp.String].ForeColor = SyntaxPalette.String;
```

## Overstappen naar 1.5

- `ThemedDialog` kleurt nu ook de tekstvakken, lijsten en boomweergaven in de dialoog, behalve waar je zelf een kleur hebt gezet. Zet `ThemeChildControls` op `false` voor het oude gedrag.
- Een `FlatButton` zonder eigen kleuren krijgt nu die van `FlatButtonStyle.Field`, in plaats van de kleur van zijn parent. `FlatButtonStyle.Toolbar` houdt de kleur van de parent.

## Voorbeeld-app

`samples/TabbedWindow.WinForms.Example` laat alle onderdelen zien, in donkere en lichte modus:

```
dotnet run --project samples/TabbedWindow.WinForms.Example
```

## Bouwen

Vereist de .NET 10 SDK op Windows.

```
dotnet test
dotnet pack src/TabbedWindow.WinForms -c Release
dotnet pack src/TabbedWindow.WinForms.Scintilla -c Release
```

De packages komen in `artifacts`.

## Uitbrengen

GitHub Actions bouwt en test elke push op `master` en elke pull request. Een tag met een versienummer zet die versie ook op nuget.org:

```
git tag v1.0.0
git push origin v1.0.0
```

Een versie op nuget.org is definitief: voor een correctie maak je een nieuwe. Een proefversie heet bijvoorbeeld `v1.1.0-beta.1`.

## Licentie

MIT
