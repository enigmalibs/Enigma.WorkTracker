using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>
/// Turns a <see cref="PhosphorIcon"/> into the geometry an <c>IconData</c> slot takes. One instance serves the
/// application, on the UI thread, and makes each geometry once: a list shows the same few icons on every row.
/// </summary>
public sealed class IconGeometryConverter : IValueConverter
{
    private readonly Dictionary<PhosphorIcon, Geometry> _geometries = [];

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PhosphorIcon icon)
        {
            return AvaloniaProperty.UnsetValue;
        }

        if (!_geometries.TryGetValue(icon, out Geometry? geometry))
        {
            geometry = PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry();
            _geometries[icon] = geometry;
        }

        return geometry;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
