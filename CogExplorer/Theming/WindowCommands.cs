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

using System.Windows;
using System.Windows.Input;

namespace CogExplorer.Theming;

/// <summary>Hooks up the caption buttons (minimize, maximize, restore, close) drawn by the Helm window template.</summary>
public static class WindowCommands
{
    /// <summary>Binds the minimise, maximise, restore and close commands for every window.</summary>
    public static void Register()
    {
        void Bind(RoutedCommand cmd, Action<Window> act, Func<Window, bool>? can = null) =>
            CommandManager.RegisterClassCommandBinding(typeof(Window), new CommandBinding(cmd,
                (s, _) => act((Window)s),
                (s, e) => { e.CanExecute = can?.Invoke((Window)s) ?? true; e.Handled = true; }));

        Bind(SystemCommands.CloseWindowCommand, SystemCommands.CloseWindow);
        Bind(SystemCommands.MinimizeWindowCommand, SystemCommands.MinimizeWindow,
            w => w.ResizeMode != ResizeMode.NoResize);
        Bind(SystemCommands.MaximizeWindowCommand, SystemCommands.MaximizeWindow,
            w => w.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip);
        Bind(SystemCommands.RestoreWindowCommand, SystemCommands.RestoreWindow);
    }
}
