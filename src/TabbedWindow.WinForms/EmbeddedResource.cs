using System;
using System.IO;
using System.Reflection;

namespace TabbedWindow.WinForms;

internal static class EmbeddedResource
{
    /// <summary>Opens a resource; when it does not exist, the error lists the names that do.</summary>
    public static Stream Open(Assembly assembly, string resourceName)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(resourceName);
        return assembly.GetManifestResourceStream(resourceName)
            ?? throw new ArgumentException(
                $"{assembly.GetName().Name} has no resource '{resourceName}'. It has: {string.Join(", ", assembly.GetManifestResourceNames())}.",
                nameof(resourceName));
    }
}
