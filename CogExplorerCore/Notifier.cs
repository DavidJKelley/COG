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
