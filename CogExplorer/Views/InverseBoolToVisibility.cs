using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CogExplorer.Views;

/// <summary>true → Collapsed, false → Visible (the view-only banner, the empty states, tiles shown only without a wallet).</summary>
public sealed class InverseBoolToVisibility : IValueConverter
{
    /// <summary>Shared instance for XAML.</summary>
    public static readonly InverseBoolToVisibility Instance = new();

    /// <summary>True gives Collapsed, anything else Visible.</summary>
    public Object Convert(Object? value, Type targetType, Object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>One-way converter: not supported.</summary>
    public Object? ConvertBack(Object? value, Type targetType, Object? parameter, CultureInfo culture) => Binding.DoNothing;
}
