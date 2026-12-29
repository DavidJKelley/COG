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
