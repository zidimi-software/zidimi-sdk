using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Zidimi.UI.Wpf.Controls.Button;

namespace Zidimi.Gallery.Models;

public sealed record ControlApiItem(string Name, string? Namespace, IReadOnlyList<string> DependencyProperties);

public static class ControlApiCatalog
{
    public static IReadOnlyList<ControlApiItem> Discover()
    {
        var asm = typeof(ZidimiButton).Assembly;
        return asm.GetExportedTypes()
            .Where(t => typeof(Control).IsAssignableFrom(t) && !t.IsAbstract)
            .Select(t => new ControlApiItem(
                t.Name,
                t.Namespace,
                t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                    .Where(f => f.FieldType == typeof(DependencyProperty))
                    .Select(f => f.Name)
                    .ToList()
            ))
            .ToList();
    }
}
