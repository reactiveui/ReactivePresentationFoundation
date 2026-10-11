// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using System.Security.Cryptography.X509Certificates;
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>Selects a signing certificate through an application callback or the Windows picker.</summary>
internal static class SignatureCertificateSelector
{
    /// <summary>Selects a certificate, preserving the parent window for the selector.</summary>
    /// <param name="selector">The optional application-provided selector.</param>
    /// <param name="parentWindow">The owner window handle.</param>
    /// <returns>The selected certificate, or null if selection was cancelled.</returns>
    internal static X509Certificate? Select(Func<IntPtr, X509Certificate?>? selector, IntPtr parentWindow) =>
        Select(selector, OperatingSystem.IsWindows() ? SelectWindows : null, parentWindow);

    /// <summary>Selects using the supplied application and platform selectors.</summary>
    /// <param name="selector">The optional application-provided selector.</param>
    /// <param name="platformSelector">The platform selector, when available.</param>
    /// <param name="parentWindow">The owner window handle.</param>
    /// <returns>The selected certificate, or null if selection was cancelled.</returns>
    internal static X509Certificate? Select(Func<IntPtr, X509Certificate?>? selector, Func<IntPtr, X509Certificate?>? platformSelector, IntPtr parentWindow) =>
        (selector ?? platformSelector ?? throw new PlatformNotSupportedException("Configure CertificateSelector to select a signing certificate on this platform."))(parentWindow);

    /// <summary>Runs the WPF-compatible Windows certificate picker.</summary>
    /// <param name="parentWindow">The owner window handle.</param>
    /// <returns>The selected certificate, or null if none is available or selection was cancelled.</returns>
    [SupportedOSPlatform("windows")]
    private static X509Certificate2? SelectWindows(IntPtr parentWindow)
    {
        using var store = new X509Store(StoreLocation.CurrentUser);
        store.Open(OpenFlags.OpenExistingOnly);
        var candidates = store.Certificates.Find(X509FindType.FindByTimeValid, TimeProvider.System.GetLocalNow().DateTime, true)
            .Find(X509FindType.FindByKeyUsage, X509KeyUsageFlags.DigitalSignature, false);
        for (var i = candidates.Count - 1; i >= 0; i--)
        {
            if (!candidates[i].HasPrivateKey)
            {
                candidates.RemoveAt(i);
            }
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        var selected = X509Certificate2UI.SelectFromCollection(candidates, SR.CertSelectionDialogTitle, SR.CertSelectionDialogMessage, X509SelectionFlag.SingleSelection, parentWindow);
        return selected.Count == 0 ? null : selected[0];
    }
}
