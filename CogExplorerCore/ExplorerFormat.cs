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
using CogSdk.Models;
using CogSdk.Payloads;

namespace CogExplorerCore
{
    /// <summary>How CogExplorer writes hashes, amounts, times and transactions.</summary>
    public static class ExplorerFormat
    {
        /// <summary>The first characters of a hash or address with an ellipsis.</summary>
        public static String Short(String? value, Int32 length = 12)
        {
            if (String.IsNullOrEmpty(value))
            {
                return String.Empty;
            }
            return value.Length <= length ? value : value.Substring(0, length) + "…";
        }

        /// <summary>"cores 2, memoryGb 8" (or the fallback for none).</summary>
        public static String Amounts(IReadOnlyDictionary<String, Double>? amounts, String none = "none")
        {
            if (amounts == null || amounts.Count == 0)
            {
                return none;
            }
            return String.Join(", ", amounts.Select(entry => entry.Key + " " + entry.Value.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        /// <summary>A UTC time and how long ago it was ("2026-12-18 10:00:00Z (5 min ago)").</summary>
        public static String When(DateTimeOffset time, DateTimeOffset now)
        {
            return time.ToString("u", CultureInfo.InvariantCulture) + " (" + Ago(now - time) + ")";
        }

        /// <summary>"just now", "5 min ago", "3 h ago", "2 d ago", or "in 4 h" for the future.</summary>
        public static String Ago(TimeSpan span)
        {
            if (span < TimeSpan.Zero)
            {
                return "in " + Ago(-span).Replace(" ago", String.Empty, StringComparison.Ordinal);
            }
            if (span.TotalSeconds < 45) return "just now";
            if (span.TotalMinutes < 90) return $"{Math.Round(span.TotalMinutes)} min ago";
            if (span.TotalHours < 36) return $"{Math.Round(span.TotalHours)} h ago";
            return $"{Math.Round(span.TotalDays)} d ago";
        }

        /// <summary>One line saying what a transaction does.</summary>
        public static String Describe(CogTransaction transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            try
            {
                return transaction.Type switch
                {
                    CogTransactionTypes.AccountRegister => Read<AccountRegistration>(transaction, payload => $"registers {(payload.Kind)} account \"{payload.Name}\""),
                    CogTransactionTypes.AccountUpdate => Read<AccountUpdate>(transaction, payload => $"changes account {Short(payload.Address, 14)}"),
                    CogTransactionTypes.ResourceRegister => Read<ResourceRegistration>(transaction, payload => $"records {payload.Kind} {payload.ResourceId} ({Amounts(payload.Capacity, "no capacity")})"),
                    CogTransactionTypes.ResourceUpdate => Read<ResourceUpdate>(transaction, payload => $"changes {payload.ResourceId}{(payload.Status != null ? " to " + payload.Status : "")}"),
                    CogTransactionTypes.ResourceHeartbeat => Read<ResourceHeartbeat>(transaction, payload => $"heartbeat of {payload.ResourceId}: {payload.Status}, in use {Amounts(payload.Usage)}"),
                    CogTransactionTypes.ResourceRetire => Read<ResourceRetirement>(transaction, payload => $"retires {payload.ResourceId}"),
                    CogTransactionTypes.AccessGrant => Read<AccessGrant>(transaction, payload => $"grants {String.Join(",", payload.Permissions)} on {payload.ResourceId} to {Short(payload.Grantee, 14)}"),
                    CogTransactionTypes.AccessRevoke => Read<AccessRevocation>(transaction, payload => $"revokes {payload.GrantId}"),
                    CogTransactionTypes.LeaseOpen => Read<LeaseRequest>(transaction, payload => $"leases {Amounts(payload.Amounts, "all")} of {payload.ResourceId} for {TimeSpan.FromSeconds(payload.DurationSeconds):g}"),
                    CogTransactionTypes.LeaseRelease => Read<LeaseRelease>(transaction, payload => $"releases {payload.LeaseId}"),
                    CogTransactionTypes.UsageReport => Read<UsageReport>(transaction, payload => $"reports {Amounts(payload.Usage)} used of {payload.ResourceId}"),
                    CogTransactionTypes.ValidatorAdd => Read<ValidatorChange>(transaction, payload => $"adds validator {Short(payload.Address, 14)}"),
                    CogTransactionTypes.ValidatorRemove => Read<ValidatorChange>(transaction, payload => $"removes validator {Short(payload.Address, 14)}"),
                    CogTransactionTypes.InstanceRegister => Read<InstanceRegistration>(transaction, payload => $"registers {payload.Product} instance {payload.InstanceId}"),
                    CogTransactionTypes.InstanceUpdate => Read<InstanceUpdate>(transaction, payload => $"changes instance {payload.InstanceId}{(payload.Status != null ? " to " + payload.Status : "")}"),
                    CogTransactionTypes.InstanceRevoke => Read<InstanceRevocation>(transaction, payload => $"revokes instance {payload.InstanceId}"),
                    _ => transaction.Type
                };
            }
            catch (InvalidDataException)
            {
                return transaction.Type + " (unreadable payload)";
            }
        }

        /// <summary>The resource id a transaction is about, or empty.</summary>
        public static String ResourceOf(CogTransaction transaction)
        {
            try
            {
                using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(transaction.Payload);
                return document.RootElement.TryGetProperty("resourceId", out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.String
                    ? value.GetString() ?? String.Empty : String.Empty;
            }
            catch (System.Text.Json.JsonException)
            {
                return String.Empty;
            }
        }

        /// <summary>Formats a payload.</summary>
        private static String Read<T>(CogTransaction transaction, Func<T, String> describe)
        {
            return describe(transaction.PayloadAs<T>());
        }

        /// <summary>JSON text indented for reading.</summary>
        public static String Pretty(String json)
        {
            if (String.IsNullOrWhiteSpace(json))
            {
                return String.Empty;
            }
            try
            {
                using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(json);
                return System.Text.Json.JsonSerializer.Serialize(document.RootElement, CogJson.Indented);
            }
            catch (System.Text.Json.JsonException)
            {
                return json;
            }
        }
    }
}
