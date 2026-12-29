// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Windows;
using System.Windows.Controls;
using CogExplorerCore;
using CogExplorer.Theming;

namespace CogExplorer.Views;

/// <summary>
/// The form of a wallet action (grant, lease, record a resource...), built from its fields: text boxes, pick lists and
/// multi-line boxes in the Helm look. Required fields are checked before the window closes.
/// </summary>
public sealed class ActionWindow : Window
{
    private readonly WalletAction _action;
    private readonly Dictionary<String, Func<String>> _readers = new Dictionary<String, Func<String>>(StringComparer.Ordinal);

    /// <summary>Creates the form with the values filled in.</summary>
    public ActionWindow(Window owner, WalletAction action, IReadOnlyDictionary<String, String> values, String signer)
    {
        _action = action;
        Owner = owner;
        Title = action.Title;
        Width = 600;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Style = (Style)owner.FindResource("HelmWindow");

        StackPanel fields = new StackPanel { Margin = new Thickness(24, 14, 24, 18) };
        fields.Children.Add(new TextBlock { Text = action.Description, TextWrapping = TextWrapping.Wrap, Style = (Style)owner.FindResource("Hint"), Margin = new Thickness(0, 0, 0, 4) });
        fields.Children.Add(new TextBlock { Text = "Signed by " + signer, TextWrapping = TextWrapping.Wrap, Foreground = (System.Windows.Media.Brush)owner.FindResource("MintBrush"), FontSize = 11.5 });
        foreach (WalletActionField field in action.Fields)
        {
            fields.Children.Add(new TextBlock { Text = field.Label + (field.Required ? " *" : ""), Style = (Style)owner.FindResource("Label") });
            String value = values.TryGetValue(field.Name, out String? given) ? given : field.Default;
            if (field.Choices != null)
            {
                ComboBox box = new ComboBox { ItemsSource = field.Choices, IsEditable = true, Text = value, ToolTip = field.Hint.Length > 0 ? field.Hint : null };
                _readers[field.Name] = () => box.Text;
                fields.Children.Add(box);
            }
            else
            {
                TextBox box = new TextBox { Text = value, Tag = field.Hint };
                if (field.Multiline)
                {
                    box.AcceptsReturn = true;
                    box.TextWrapping = TextWrapping.Wrap;
                    box.Height = 72;
                    box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                }
                _readers[field.Name] = () => box.Text;
                fields.Children.Add(box);
            }
            if (field.Hint.Length > 0 && (field.Choices != null || field.Multiline))
            {
                fields.Children.Add(new TextBlock { Text = field.Hint, Style = (Style)owner.FindResource("Hint"), TextWrapping = TextWrapping.Wrap });
            }
        }

        Button ok = new Button { Content = "Sign and send", MinWidth = 130, IsDefault = true, Style = (Style)owner.FindResource("CyanButton") };
        Button cancel = new Button { Content = "Cancel", MinWidth = 92, IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        ok.Click += Ok_Click;
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        Border bar = new Border
        {
            Background = (System.Windows.Media.Brush)owner.FindResource("HullBrush"),
            BorderBrush = (System.Windows.Media.Brush)owner.FindResource("LineBrush"),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(24, 12, 24, 12),
            Child = buttons
        };
        DockPanel root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Bottom);
        root.Children.Add(bar);
        root.Children.Add(new ScrollViewer { Content = fields, MaxHeight = 640, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
    }

    /// <summary>The values typed, by field name.</summary>
    public Dictionary<String, String> Values => _readers.ToDictionary(entry => entry.Key, entry => entry.Value().Trim(), StringComparer.Ordinal);

    /// <summary>Checks the required fields and closes with true.</summary>
    private void Ok_Click(Object sender, RoutedEventArgs e)
    {
        Dictionary<String, String> values = Values;
        WalletActionField? missing = _action.Fields.FirstOrDefault(field => field.Required && values.GetValueOrDefault(field.Name, "").Length == 0);
        if (missing != null)
        {
            HelmDialog.Show(this, missing.Label + " is required.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DialogResult = true;
    }
}
