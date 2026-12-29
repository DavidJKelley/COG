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

namespace CogExplorer.Views;

/// <summary>One-line questions in the Helm look: a name, a password, or a choice from a list.</summary>
public static class Prompt
{
    /// <summary>The trimmed answer, or null when cancelled or left empty; okText names the button.</summary>
    public static String? Ask(Window owner, String title, String hint, String initial = "", String okText = "OK")
    {
        TextBox box = new TextBox { Text = initial, FontSize = 14, Padding = new Thickness(6, 4, 6, 4) };
        return Show(owner, title, hint, box, okText, () => box.Focus(), () => box.SelectAll()) && box.Text.Trim().Length > 0 ? box.Text.Trim() : null;
    }

    /// <summary>
    /// A password, or null when cancelled. With allowEmpty an empty password is returned as "" (for example "no password");
    /// with confirm the password is typed twice and must match.
    /// </summary>
    public static String? AskPassword(Window owner, String title, String hint, Boolean allowEmpty = false, Boolean confirm = false, String okText = "OK")
    {
        while (true)
        {
            PasswordBox first = new PasswordBox { FontSize = 14, Padding = new Thickness(6, 4, 6, 4) };
            PasswordBox second = new PasswordBox { FontSize = 14, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 8, 0, 0) };
            StackPanel boxes = new StackPanel();
            boxes.Children.Add(first);
            if (confirm)
            {
                boxes.Children.Add(new TextBlock { Text = "AGAIN", Style = (Style)owner.FindResource("Label") });
                boxes.Children.Add(second);
            }
            if (!Show(owner, title, hint, boxes, okText, () => first.Focus(), null))
            {
                return null;
            }
            if (confirm && first.Password != second.Password)
            {
                CogExplorer.Theming.HelmDialog.Show(owner, "The two passwords are not the same.", title, MessageBoxButton.OK, MessageBoxImage.Warning);
                continue;
            }
            if (first.Password.Length == 0 && !allowEmpty)
            {
                return null;
            }
            return first.Password;
        }
    }

    /// <summary>The chosen item, or null when cancelled.</summary>
    public static T? Choose<T>(Window owner, String title, String hint, IReadOnlyList<T> items, String okText = "OK") where T : class
    {
        ListBox list = new ListBox { ItemsSource = items, Height = 220, SelectedIndex = items.Count > 0 ? 0 : -1 };
        Boolean accepted = Show(owner, title, hint, list, okText, () => list.Focus(), null, list);
        return accepted ? list.SelectedItem as T : null;
    }

    /// <summary>Shows the dialog with the content; true when OK was pressed.</summary>
    private static Boolean Show(Window owner, String title, String hint, FrameworkElement content, String okText, Action focus, Action? afterFocus, ListBox? doubleClickList = null)
    {
        TextBlock text = new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10), Style = (Style)owner.FindResource("Hint") };
        Button ok = new Button { Content = okText, MinWidth = 92, IsDefault = true, Margin = new Thickness(8, 0, 0, 0), Style = (Style)owner.FindResource("CyanButton") };
        Button cancel = new Button { Content = "Cancel", MinWidth = 92, IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        StackPanel bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        bar.Children.Add(ok);
        bar.Children.Add(cancel);
        StackPanel panel = new StackPanel { Margin = new Thickness(24, 18, 24, 18) };
        panel.Children.Add(text);
        panel.Children.Add(content);
        panel.Children.Add(bar);

        Window window = new Window
        {
            Title = title, Width = 520, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, Owner = owner,
            Content = panel, Style = (Style)owner.FindResource("HelmWindow"), WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        Boolean accepted = false;
        ok.Click += (_, _) => { accepted = true; window.Close(); };
        if (doubleClickList != null)
        {
            doubleClickList.MouseDoubleClick += (_, _) => { if (doubleClickList.SelectedItem != null) { accepted = true; window.Close(); } };
        }
        window.Loaded += (_, _) => { focus(); afterFocus?.Invoke(); };
        window.ShowDialog();
        return accepted;
    }
}
