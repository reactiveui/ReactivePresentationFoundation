// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks service acquisition, failure precedence and original user exceptions.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Missing initial state is rejected before checking or invoking a provider.</summary>
    /// <param name="useProvider">Whether an actual provider is supplied.</param>
    private static void MissingInitialValue(bool useProvider)
    {
        var extension = new TypeExtension();
        var provider = new Resolver(typeof(string));
        _ = Expect<InvalidOperationException>(() => extension.ProvideValue(useProvider ? provider : null));
        State(extension, null, null);
        Require(provider.Services == 0 && provider.Resolutions == 0, "Unset name failure precedes provider work.");
    }

    /// <summary>An unresolved name identifies a null provider without changing state.</summary>
    private static void NullProvider()
    {
        var extension = new TypeExtension(OriginalName);
        Require(Expect<ArgumentNullException>(() => extension.ProvideValue(serviceProvider: null)).ParamName == "serviceProvider", "Name mode requires the named service provider.");
        State(extension, null, OriginalName);
    }

    /// <summary>Missing, unrelated and throwing services do not install a result or replace an original error.</summary>
    /// <param name="failure">The independently observed user service outcome.</param>
    private static void FailedService(ServiceFailure failure)
    {
        var extension = new TypeExtension(OriginalName);
        var original = new InvalidOperationException("user service failure");
        var provider = new Resolver
        {
            Service = _ => failure switch
            {
                ServiceFailure.Missing => null,
                ServiceFailure.Wrong => new object(),
                _ => throw original,
            },
        };
        var actual = Expect<InvalidOperationException>(() => extension.ProvideValue(provider));
        Require(
            (failure != ServiceFailure.Throws || ReferenceEquals(actual, original)) && provider.Services == 1 && provider.Resolutions == 0,
            "Failed acquisition does not resolve and preserves a thrown user error.");
        State(extension, null, OriginalName);
        Require(ReferenceEquals(extension.ProvideValue(new Resolver(typeof(int))), typeof(int)), "An independent valid provider recovers after failed acquisition.");
    }

    /// <summary>Null or throwing resolutions retry and preserve original exception identity.</summary>
    /// <param name="throws">Whether the resolver throws rather than returning null.</param>
    private static void FailedResolver(bool throws)
    {
        var extension = new TypeExtension(OriginalName);
        var original = new InvalidOperationException("user resolver failure");
        var provider = new Resolver { Resolution = _ => throws ? throw original : null };
        var first = Expect<InvalidOperationException>(() => extension.ProvideValue(provider));
        State(extension, null, OriginalName);
        var second = Expect<InvalidOperationException>(() => extension.ProvideValue(provider));
        Require(
            (!throws || (ReferenceEquals(first, original) && ReferenceEquals(second, original))) && provider.Services == RepeatedFailures && provider.Resolutions == RepeatedFailures,
            "No success cache is introduced after null or throwing resolution.");
        Require(ReferenceEquals(extension.ProvideValue(new Resolver(typeof(int))), typeof(int)), "A later real provider resolves after both failures.");
    }
}
