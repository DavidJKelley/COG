// Copyright (c) 2026 iEmbodied.ai
//
// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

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
