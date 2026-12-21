using System.Collections.Generic;

namespace TabbedWindow.WinForms.Example;

/// <summary>What the example remembers, in a <see cref="JsonSettingsStore{T}"/>.</summary>
internal sealed class ExampleSettings
{
    public AppTheme Theme { get; set; } = AppTheme.Dark;

    public WindowPlacement? Placement { get; set; }

    public List<string> RecentFiles { get; set; } = [];
}
