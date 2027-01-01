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

using System.Windows.Input;

namespace CogExplorer;

/// <summary>A command for key bindings.</summary>
public sealed class RelayCommand(Action action) : ICommand
{
    /// <summary>Never raised: the command can always run.</summary>
    public event EventHandler? CanExecuteChanged { add { } remove { } }

    /// <summary>Always true.</summary>
    public Boolean CanExecute(Object? parameter) => true;

    /// <summary>Runs the action.</summary>
    public void Execute(Object? parameter) => action();
}
