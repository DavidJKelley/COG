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
    /// <summary>
    /// Something the open wallet key can do on the chain: a form (Fields) and the code that sends the signed transaction.
    /// </summary>
    public sealed class WalletAction
    {
        /// <summary>Creates an action.</summary>
        public WalletAction(String key, String title, String description, IReadOnlyList<WalletActionField> fields,
            Func<CogExplorerSession, IReadOnlyDictionary<String, String>, CancellationToken, Task<WalletActionResult>> execute)
        {
            Key = key;
            Title = title;
            Description = description;
            Fields = fields;
            _execute = execute;
        }

        /// <summary>The code that sends the transaction.</summary>
        private readonly Func<CogExplorerSession, IReadOnlyDictionary<String, String>, CancellationToken, Task<WalletActionResult>> _execute;

        /// <summary>A short key (register, resource, grant, revoke, lease, release, usage, heartbeat).</summary>
        public String Key { get; }

        /// <summary>The form's title.</summary>
        public String Title { get; }

        /// <summary>What it does, shown at the top of the form.</summary>
        public String Description { get; }

        /// <summary>The form's fields.</summary>
        public IReadOnlyList<WalletActionField> Fields { get; }

        /// <summary>The fields' default values, optionally with some filled from the item open in the explorer.</summary>
        public Dictionary<String, String> Defaults(IReadOnlyDictionary<String, String>? context = null)
        {
            Dictionary<String, String> values = Fields.ToDictionary(field => field.Name, field => field.Default, StringComparer.Ordinal);
            if (context != null)
            {
                foreach (KeyValuePair<String, String> entry in context.Where(entry => values.ContainsKey(entry.Key) && entry.Value.Length > 0))
                {
                    values[entry.Key] = entry.Value;
                }
            }
            return values;
        }

        /// <summary>
        /// Checks the values and sends the transaction with the session's wallet key. Throws InvalidOperationException
        /// without a key or when a required field is empty, FormatException on a bad value and CogApiException when COG
        /// rejects the transaction.
        /// </summary>
        public Task<WalletActionResult> ExecuteAsync(CogExplorerSession session, IReadOnlyDictionary<String, String> values, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(values);
            if (!session.HasWallet)
            {
                throw new InvalidOperationException("Open a wallet key first: transactions are signed with it.");
            }
            WalletActionField? missing = Fields.FirstOrDefault(field => field.Required && String.IsNullOrWhiteSpace(values.GetValueOrDefault(field.Name)));
            if (missing != null)
            {
                throw new InvalidOperationException(missing.Label + " is required.");
            }
            return _execute(session, values, cancellationToken);
        }
    }
}
