using Grievance.Domain.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;

namespace Grievance.Api;

/// <summary>
/// Configures which reverse proxies may supply <c>X-Forwarded-*</c> headers.
/// <para>
/// Extracted from Program.cs so it can be asserted directly. Clearing
/// <see cref="ForwardedHeadersOptions.KnownNetworks"/> and
/// <see cref="ForwardedHeadersOptions.KnownProxies"/> makes the framework trust forwarded headers
/// from any remote client, which lets a caller spoof its own IP address and scheme, so the framework
/// defaults are kept and only explicitly configured proxy addresses are added.
/// </para>
/// </summary>
public static class ProxyTrustConfiguration
{
    public static void Apply(ForwardedHeadersOptions options, AppOptions appOptions)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(appOptions);

        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        foreach (var proxy in appOptions.TrustedProxies)
            if (!options.KnownProxies.Contains(proxy))
                options.KnownProxies.Add(proxy);
    }
}
