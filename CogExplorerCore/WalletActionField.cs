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

namespace CogExplorerCore
{
    /// <summary>One field of a wallet action's form.</summary>
    /// <param name="Name">The key the action reads.</param>
    /// <param name="Label">The label shown.</param>
    /// <param name="Hint">What to type, shown under the field.</param>
    /// <param name="Default">The value filled in.</param>
    /// <param name="Required">Whether the action needs a value.</param>
    /// <param name="Choices">When set, the field is a pick list of these values.</param>
    /// <param name="Multiline">Whether the field takes several lines.</param>
    public sealed record WalletActionField(String Name, String Label, String Hint = "", String Default = "", Boolean Required = false,
        IReadOnlyList<String>? Choices = null, Boolean Multiline = false);
}
