using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CogExplorerCore
{
    /// <summary>Base class for bindable objects: raises PropertyChanged.</summary>
    public abstract class Notifier : INotifyPropertyChanged
    {
        /// <summary>Raised when a property value changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Sets a backing field and raises PropertyChanged when the value changed; returns true when it did.</summary>
        protected Boolean Set<T>(ref T field, T value, [CallerMemberName] String? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }
            field = value;
            Changed(name);
            return true;
        }

        /// <summary>Raises PropertyChanged for a property (the caller by default).</summary>
        protected void Changed([CallerMemberName] String? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
