// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PTConverter.cs.
namespace System.Printing.Interop;

#nullable disable annotations

/// <summary>
/// Converts print settings between a print ticket and a DEVMODE, the structure Windows printer drivers keep their settings in. The
/// conversion covers the public part of the DEVMODE and needs no printer driver, so it gives the same result on every platform.
/// </summary>
public sealed partial class PrintTicketConverter : IDisposable
{
    /// <summary>The provider that converts the settings: the print ticket provider of Windows, or the conversion over the public part of the DEVMODE.</summary>
    private readonly IPrintTicketProvider _provider;

    /// <summary>The thread that created the converter and may use it.</summary>
    private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;

    /// <summary>Stores whether the converter has been disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="PrintTicketConverter"/> class.</summary>
    /// <param name="deviceName">The name of the printer the settings are for.</param>
    /// <param name="clientPrintSchemaVersion">The version of the Print Schema the caller uses, from one to <see cref="MaxPrintSchemaVersion"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The version is not supported.</exception>
    public PrintTicketConverter(string deviceName, int clientPrintSchemaVersion)
    {
        ArgumentNullException.ThrowIfNull(deviceName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(clientPrintSchemaVersion, MaxPrintSchemaVersion);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clientPrintSchemaVersion);
        _provider = OperatingSystem.IsWindows()
            ? new NativePrintTicketProvider(new PrntvptNative(), deviceName, MaxPrintSchemaVersion, clientPrintSchemaVersion)
            : new ManagedPrintTicketProvider(deviceName, CreateDefaults());
    }

    /// <summary>Initializes a new instance of the <see cref="PrintTicketConverter"/> class over a provider.</summary>
    /// <param name="provider">The provider that converts the settings.</param>
    internal PrintTicketConverter(IPrintTicketProvider provider) => _provider = provider;

    /// <summary>Gets the highest version of the Print Schema the converter supports.</summary>
    public static int MaxPrintSchemaVersion => 1;

    /// <summary>Converts a DEVMODE to a print ticket with the settings of a whole job.</summary>
    /// <param name="devMode">The bytes of the DEVMODE.</param>
    /// <returns>The print ticket.</returns>
    public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode) => ConvertDevModeToPrintTicket(devMode, PrintTicketScope.JobScope);

    /// <summary>Converts a DEVMODE to a print ticket.</summary>
    /// <param name="devMode">The bytes of the DEVMODE.</param>
    /// <param name="scope">The scope of the settings the print ticket receives: a page, a document or the whole job.</param>
    /// <returns>The print ticket.</returns>
    /// <exception cref="ObjectDisposedException">The converter has been disposed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The scope is not a valid value.</exception>
    public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode, PrintTicketScope scope)
    {
        VerifyUse();
        ArgumentNullException.ThrowIfNull(devMode);
        ThrowIfNotScope(scope);
        return _provider.ConvertDevModeToPrintTicket(devMode, scope);
    }

    /// <summary>Converts a print ticket to a DEVMODE with the settings of a whole job.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="baseType">The defaults the DEVMODE starts from.</param>
    /// <returns>The bytes of the DEVMODE.</returns>
    public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType) =>
        ConvertPrintTicketToDevMode(printTicket, baseType, PrintTicketScope.JobScope);

    /// <summary>Converts a print ticket to a DEVMODE.</summary>
    /// <param name="printTicket">The print ticket.</param>
    /// <param name="baseType">
    /// The defaults the DEVMODE starts from: those of the user or those of the printer. Both start from a DEVMODE in which no field is
    /// set, because the converter does not ask a printer driver for its defaults.
    /// </param>
    /// <param name="scope">The scope of the settings the DEVMODE receives: a page, a document or the whole job.</param>
    /// <returns>The bytes of the DEVMODE.</returns>
    /// <exception cref="ObjectDisposedException">The converter has been disposed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The base type or the scope is not a valid value.</exception>
    public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType, PrintTicketScope scope)
    {
        VerifyUse();
        ArgumentNullException.ThrowIfNull(printTicket);
        if (baseType is not (BaseDevModeType.UserDefault or BaseDevModeType.PrinterDefault))
        {
            throw new ArgumentOutOfRangeException(nameof(baseType));
        }

        ThrowIfNotScope(scope);
        return _provider.ConvertPrintTicketToDevMode(printTicket, baseType, scope);
    }

    /// <summary>Releases the converter, after which it converts nothing more.</summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _provider.Dispose();
    }

    /// <summary>Gets the source of the default settings of the printers of the print system, for platforms that have no driver to ask.</summary>
    /// <returns>The source; null when the stage of the assembly cannot reach the print system. Each stage of the assembly implements this in a file of its own.</returns>
    private static partial IPrintTicketDefaults CreateDefaults();

    /// <summary>Fails for a scope that is not a page, a document or a job.</summary>
    /// <param name="scope">The scope.</param>
    /// <exception cref="ArgumentOutOfRangeException">The scope is not a valid value.</exception>
    private static void ThrowIfNotScope(PrintTicketScope scope)
    {
        if (scope is PrintTicketScope.PageScope or PrintTicketScope.DocumentScope or PrintTicketScope.JobScope)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(scope));
    }

    /// <summary>Fails when the converter has been disposed or is used from a thread other than the one that created it.</summary>
    /// <exception cref="ObjectDisposedException">The converter has been disposed.</exception>
    /// <exception cref="InvalidOperationException">Another thread owns the converter.</exception>
    private void VerifyUse()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (_ownerThreadId == Environment.CurrentManagedThreadId)
        {
            return;
        }

        throw new InvalidOperationException("The calling thread cannot access this object because a different thread owns it.");
    }
}
