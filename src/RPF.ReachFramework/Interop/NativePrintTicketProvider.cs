// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PTProvider.cs.
using System.IO;

namespace System.Printing.Interop;

/// <summary>Converts print settings with the print ticket provider of the operating system, which asks the driver of the printer.</summary>
internal sealed class NativePrintTicketProvider : IPrintTicketProvider
{
    /// <summary>The HRESULT of markup that is not valid Print Schema XML.</summary>
    private const int XmlInvalid = unchecked((int)0xC00CE225);

    /// <summary>The HRESULT of a print ticket that is not well formed.</summary>
    private const int PrintTicketFormat = unchecked((int)0x80040003);

    /// <summary>The operating system functions.</summary>
    private readonly IPrintTicketNative _native;

    /// <summary>The name of the printer.</summary>
    private readonly string _deviceName;

    /// <summary>The handle of the provider, which closes the provider once.</summary>
    private readonly PrintTicketProviderHandle _provider;

    /// <summary>Initializes a new instance of the <see cref="NativePrintTicketProvider"/> class and binds it to a printer.</summary>
    /// <param name="native">The operating system functions.</param>
    /// <param name="deviceName">The name of the printer.</param>
    /// <param name="maxVersion">The highest version of the Print Schema the caller supports.</param>
    /// <param name="clientVersion">The version of the Print Schema the caller prefers.</param>
    /// <exception cref="PrintQueueException">The provider cannot be bound to the printer, for example because the printer does not exist.</exception>
    internal NativePrintTicketProvider(IPrintTicketNative native, string deviceName, int maxVersion, int clientVersion)
    {
        _native = native;
        _deviceName = deviceName;
        var result = native.OpenProvider(deviceName, maxVersion, clientVersion, out var provider, out _);
        if (result < 0)
        {
            throw new PrintQueueException(result, PrintSystemMessages.ProviderBindFail, deviceName);
        }

        _provider = new(native, provider);
    }

    /// <inheritdoc/>
    public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode, PrintTicketScope scope)
    {
        var result = _native.ConvertDevModeToPrintTicket(Provider(), devMode, scope, out var xml);
        if (result < 0)
        {
            throw new PrintQueueException(result, PrintSystemMessages.ProviderDevMode2PrintTicketFail, _deviceName);
        }

        using var stream = new MemoryStream(xml, false);
        return new(stream);
    }

    /// <inheritdoc/>
    public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType, PrintTicketScope scope)
    {
        using var markup = printTicket.GetXmlStream();
        var result = _native.ConvertPrintTicketToDevMode(Provider(), markup.ToArray(), baseType, scope, out var devMode, out var errorMessage);
        if (result >= 0)
        {
            return devMode;
        }

        if (result is XmlInvalid or PrintTicketFormat)
        {
            throw new ArgumentException($"PrintTicket XML is not well-formed. {errorMessage}", nameof(printTicket));
        }

        throw new PrintQueueException(result, PrintSystemMessages.ProviderPrintTicket2DevModeFail, _deviceName, errorMessage ?? string.Empty);
    }

    /// <inheritdoc/>
    public void Dispose() => _provider.Dispose();

    /// <summary>Gets the handle of the provider, which the operating system functions hold while they use it.</summary>
    /// <returns>The handle.</returns>
    /// <exception cref="ObjectDisposedException">The provider has been closed.</exception>
    private PrintTicketProviderHandle Provider()
    {
        ObjectDisposedException.ThrowIf(_provider.IsClosed, this);
        return _provider;
    }
}
