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
- `FlatButton`: een knop zonder rand, ook in donkere modus. Kleuren stel je in via `BackColor` en `FlatAppearance`; een afgeleide knop kiest met `TextFont` een ander font.
- `ChoiceBox`: een keuzelijst in dezelfde stijl, met vrije hoogte. Vul `Items` en lees `SelectedItem`.
- `BoxSplitter`: een sleepbalk die de hoogte van het vak erboven verandert, voor vakken onder elkaar in een scrollend paneel.
- `MarkdownView`: alleen-lezen weergave van markdown, met selecteerbare tekst, tabellen, YAML front matter en zoom (Ctrl+muiswiel). Vul `Markdown`; klikken op links en het laden van afbeeldingen regel je zelf via `LinkClicked` en `ImageRequested`.
- `ChatInputControl`: invoer voor een chat, met een tekstvak dat meegroeit en een verzendknop die een stopknop wordt zolang `Generating` aan staat. Enter verstuurt (`MessageSubmitted`), Shift+Enter begint een nieuwe regel. Met `AllowImages` kun je afbeeldingen toevoegen of plakken.
- `ThemedDialog`: basisklasse voor dialogen, met de kleuren van het hoofdvenster, ook in de titelbalk (Windows 11).
- `AppPalette` en `NativeTheme`: de kleuren en het donkere thema voor eigen controls. Voor lijsten en invoervelden zijn er `HeaderBack`, `HeaderFore`, `RowHover`, `RowSelected` (gelijk aan `SelectionBack`), `RowSelectedInactive`, `InputBorder` en `InputFocusBorder`; `NativeTheme.UseDarkHeaderTheme` maakt de kolomkop van een `ListView` donker.
- `AppMenuRenderer` mag je afleiden, bijvoorbeeld om de uitgeschakelde variant van een icoon zelf te tekenen.

## Installeren

```
dotnet add package TabbedWindow.WinForms
```

## Gebruik

Zet in `Program.cs` de kleurmodus vóór het eerste venster; `AppPalette` leest die één keer:

```csharp
ApplicationConfiguration.Initialize();
Application.SetColorMode(SystemColorMode.Dark);
Application.Run(new MainForm());
```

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
        => Task.FromResult(MessageBox.Show("Sluiten?", Text, MessageBoxButtons.YesNo) == DialogResult.Yes);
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
view.LinkClicked += (_, e) => MessageBox.Show(e.Target);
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
```

Het package komt in `artifacts`.

## Uitbrengen

GitHub Actions bouwt en test elke push op `master` en elke pull request. Een tag met een versienummer zet die versie ook op nuget.org:

```
git tag v1.0.0
git push origin v1.0.0
```

Een versie op nuget.org is definitief: voor een correctie maak je een nieuwe. Een proefversie heet bijvoorbeeld `v1.1.0-beta.1`.

## Licentie

MIT
