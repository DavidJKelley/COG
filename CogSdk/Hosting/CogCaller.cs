using Microsoft.AspNetCore.Http;

namespace CogSdk.Hosting
{
    /// <summary>Who called a COG-protected endpoint: set by the access middleware in HttpContext.Items.</summary>
    public sealed class CogCaller
    {
        /// <summary>The key of HttpContext.Items the caller is kept under.</summary>
        public const String ItemKey = "CogCaller";

        /// <summary>The caller's address.</summary>
        public String Address { get; init; } = String.Empty;

        /// <summary>The permission that was checked.</summary>
        public String Permission { get; init; } = String.Empty;

        /// <summary>The grant that allowed it (empty for the owner or an admin).</summary>
        public String GrantId { get; init; } = String.Empty;

        /// <summary>Why it was allowed (owner, admin, grant).</summary>
        public String Reason { get; init; } = String.Empty;

        /// <summary>The caller of the current request, or null when the endpoint is not protected.</summary>
        public static CogCaller? From(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Items.TryGetValue(ItemKey, out Object? value) ? value as CogCaller : null;
        }
    }
}
