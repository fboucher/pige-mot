using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace PigeMot.Web;

public static class TrustedProxies
{
    /// <summary>
    /// Reads the player's real address and HTTPS from the headers of the proxies in front of the app.
    /// Anyone can send those headers, so they only count when they come from a listed network.
    /// </summary>
    public static void AddTrustedProxies(this IServiceCollection services, string? networks)
    {
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            var separators = new[] { ',', ' ' };
            foreach (var network in (networks ?? "").Split(separators, StringSplitOptions.RemoveEmptyEntries))
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }
            // Nothing is trusted by default: with an empty list, ASP.NET Core would trust everyone.
            options.ForwardedHeaders = options.KnownIPNetworks.Count == 0
                ? ForwardedHeaders.None
                : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Go back through every listed proxy, up to the first address that is not one of them.
            options.ForwardLimit = null;
        });
    }
}
