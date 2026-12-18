using System;
using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal sealed class MarkdownFonts : IDisposable
{
    private const string FallbackCodeFamily = "Consolas";

    private readonly Dictionary<(LayoutFontRole Role, FontStyle Style), Font> _cache = new();
    private readonly Font _baseFont;
    private readonly MarkdownViewMetrics _metrics;
    private readonly FontFamily _codeFamily;
    private readonly float _zoom;

    public MarkdownFonts(Font baseFont, MarkdownViewMetrics metrics, string codeFontFamily, float zoom = 1f)
    {
        _baseFont = baseFont ?? throw new ArgumentNullException(nameof(baseFont));
        _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        _codeFamily = ResolveFamily(codeFontFamily);
        _zoom = zoom > 0f && !float.IsNaN(zoom) ? zoom : 1f;
    }

    public static LayoutFontRole HeadingRole(int level)
        => LayoutFontRole.Heading1 + (Math.Clamp(level, 1, 5) - 1);

    public Font Get(LayoutFontRole role, MarkdownStyle style)
    {
        if ((style & MarkdownStyle.Code) != 0 || IsFrontMatter(role))
        {
            role = LayoutFontRole.Code;
        }

        FontStyle fontStyle = FontStyle.Regular;
        if ((style & MarkdownStyle.Bold) != 0 || (IsHeading(role) && HeadingFont(role).Bold))
        {
            fontStyle |= FontStyle.Bold;
        }

        if ((style & MarkdownStyle.Italic) != 0)
        {
            fontStyle |= FontStyle.Italic;
        }

        var key = (role, fontStyle);
        if (!_cache.TryGetValue(key, out var font))
        {
            font = Create(role, fontStyle);
            _cache[key] = font;
        }

        return font;
    }

    public void Dispose()
    {
        foreach (Font font in _cache.Values)
        {
            font.Dispose();
        }

        _cache.Clear();
        _codeFamily.Dispose();
    }

    private float BaseSize => _baseFont.SizeInPoints * _zoom;

    private static bool IsHeading(LayoutFontRole role)
        => role >= LayoutFontRole.Heading1 && role <= LayoutFontRole.Heading5;

    private static bool IsFrontMatter(LayoutFontRole role)
        => role is LayoutFontRole.FrontMatterKey or LayoutFontRole.FrontMatterValue;

    private Font Create(LayoutFontRole role, FontStyle style)
    {
        if (role == LayoutFontRole.Code)
        {
            return new Font(_codeFamily, BaseSize, style);
        }

        if (!IsHeading(role))
        {
            return new Font(_baseFont.FontFamily, BaseSize, style);
        }

        float size = BaseSize * _metrics.HeadingScale(LevelOf(role));
        using FontFamily? family = TryGetFamily(HeadingFont(role).Family);
        return new Font(family ?? _baseFont.FontFamily, size, style);
    }

    private MarkdownHeadingFont HeadingFont(LayoutFontRole role) => _metrics.HeadingFont(LevelOf(role));

    private static int LevelOf(LayoutFontRole heading) => heading - LayoutFontRole.Heading1 + 1;

    private static FontFamily ResolveFamily(string name)
    {
        return TryGetFamily(name) ?? TryGetFamily(FallbackCodeFamily) ?? FontFamily.GenericMonospace;
    }

    /// <summary>The font family, or null when there is no name or it is not installed.</summary>
    private static FontFamily? TryGetFamily(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        try
        {
            return new FontFamily(name);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
