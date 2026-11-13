// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Printing;
using System.Reflection;
using System.Runtime.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests the print system exception family.</summary>
public sealed class PrintSystemExceptionTests
{
    /// <summary>The generic print system message.</summary>
    private const string GenericMessage = "Print System exception.";

    /// <summary>The resource key of a message that takes an error description.</summary>
    private const string PurgeKey = "PrintSystemException.PrintQueue.Purge";

    /// <summary>The start of the message stored under <see cref="PurgeKey"/>.</summary>
    private const string PurgePrefix = "An exception occurred while the queue was purged. Win32 error: ";

    /// <summary>Text that is not a resource key.</summary>
    private const string PlainText = "The tray is empty.";

    /// <summary>A printer name.</summary>
    private const string Printer = "Office printer";

    /// <summary>A print server name.</summary>
    private const string Server = "print-server";

    /// <summary>A job name.</summary>
    private const string Job = "Quarterly report";

    /// <summary>An attribute that was committed.</summary>
    private const string Committed = "Comment";

    /// <summary>An attribute that failed to commit.</summary>
    private const string Failed = "Location";

    /// <summary>Text reported by a printer.</summary>
    private const string PrinterText = " Paper jam.";

    /// <summary>A job identifier.</summary>
    private const int JobNumber = 42;

    /// <summary>The HRESULT WPF reports for every Win32 code it wraps, because it keeps only the severity bit of the code.</summary>
    private const int Win32Generic = unchecked((int)0x8007_0000);

    /// <summary>The access denied HRESULT of the Win32 facility.</summary>
    private const int AccessDenied = unchecked((int)0x8007_0005);

    /// <summary>An HRESULT outside the Win32 facility.</summary>
    private const int InterfaceError = unchecked((int)0x8004_0005);

    /// <summary>Verifies the default constructors use the WPF resource messages and error codes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultConstructorsUseTheResourceMessages()
    {
        var system = new PrintSystemException();
        var queue = new PrintQueueException();
        var server = new PrintServerException();
        var job = new PrintJobException();
        var canceled = new PrintingCanceledException();
        var commit = new PrintCommitAttributesException();

        await Assert.That(system.Message).IsEqualTo(GenericMessage);
        await Assert.That(system.HResult).IsEqualTo(Win32Generic);
        await Assert.That(queue.Message).StartsWith("An exception occurred while creating the PrintQueue object. Win32 error: ");
        await Assert.That(queue.PrinterName).IsNull();
        await Assert.That(server.Message).StartsWith("An exception occurred while creating the PrintServer object. Win32 error: ");
        await Assert.That(server.ServerName).IsNull();
        await Assert.That(job.Message).IsEqualTo(GenericMessage);
        await Assert.That(canceled.Message).StartsWith("Printing was canceled. Win32 error: ");
        await Assert.That(canceled.HResult).IsEqualTo(Win32Generic);
        await Assert.That(commit.Message).IsEqualTo("An exception occurred while committing the properties.");
    }

    /// <summary>Verifies the message is completed with a description for Win32 codes and with the number for other codes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MessageDescribesTheErrorCode()
    {
        var win32 = new PrintSystemException(AccessDenied, PurgeKey);
        var other = new PrintSystemException(InterfaceError, PurgeKey);
        var printer = new PrintSystemException(InterfaceError, PurgeKey, PrinterText);
        var inner = new InvalidOperationException(PlainText);
        var wrapped = new PrintSystemException(InterfaceError, PurgeKey, inner);
        var number = InterfaceError.ToString(CultureInfo.CurrentCulture);

        await Assert.That(win32.Message).StartsWith(PurgePrefix);
        await Assert.That(win32.Message.Length).IsGreaterThan(PurgePrefix.Length);
        await Assert.That(win32.Message).DoesNotContain(AccessDenied.ToString(CultureInfo.CurrentCulture));
        await Assert.That(win32.HResult).IsEqualTo(AccessDenied);
        await Assert.That(other.Message).IsEqualTo(PurgePrefix + number);
        await Assert.That(printer.Message).IsEqualTo($"{PurgePrefix}{number}{PrinterText}");
        await Assert.That(wrapped.InnerException).IsSameReferenceAs(inner);
        await Assert.That(wrapped.HResult).IsEqualTo(InterfaceError);
    }

    /// <summary>Verifies text that is not a resource key is kept as the message, and the unsupported-printing exception ignores its message.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PlainTextIsKeptAndNotSupportedIgnoresIt()
    {
        var plain = new PrintSystemException(PlainText);
        var coded = new PrintQueueException(AccessDenied, PlainText, Printer);
        var unsupported = new PrintingNotSupportedException(PlainText);
        var inner = new InvalidOperationException(PlainText);
        var unsupportedInner = new PrintingNotSupportedException(PlainText, inner);

        await Assert.That(plain.Message).IsEqualTo(PlainText);
        await Assert.That(plain.HResult).IsEqualTo(Win32Generic);
        await Assert.That(coded.Message).IsEqualTo(PlainText);
        await Assert.That(new PrintingNotSupportedException().Message).IsEqualTo(GenericMessage);
        await Assert.That(unsupported.Message).IsEqualTo(GenericMessage);
        await Assert.That(unsupportedInner.Message).IsEqualTo(GenericMessage);
        await Assert.That(unsupportedInner.InnerException).IsSameReferenceAs(inner);
    }

    /// <summary>Verifies the queue, server and job exceptions carry the names and identifiers they are given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExceptionsCarryTheirNames()
    {
        var inner = new InvalidOperationException(PlainText);
        var queue = new PrintQueueException(AccessDenied, PurgeKey, Printer, inner);
        var queueWithText = new PrintQueueException(InterfaceError, PurgeKey, Printer, " Offline.");
        var server = new PrintServerException(AccessDenied, PurgeKey, Server, inner);
        var job = new PrintJobException(AccessDenied, PurgeKey, Printer, Job, JobNumber, inner);
        var canceled = new PrintingCanceledException(AccessDenied, PurgeKey, Printer, Job, JobNumber);

        await Assert.That(queue.PrinterName).IsEqualTo(Printer);
        await Assert.That(queue.HResult).IsEqualTo(AccessDenied);
        await Assert.That(queue.InnerException).IsSameReferenceAs(inner);
        await Assert.That(queueWithText.Message).EndsWith(" Offline.");
        await Assert.That(server.ServerName).IsEqualTo(Server);
        await Assert.That(server.HResult).IsEqualTo(AccessDenied);
        await Assert.That(job.PrintQueueName).IsEqualTo(Printer);
        await Assert.That(job.JobName).IsEqualTo(Job);
        await Assert.That(job.JobId).IsEqualTo(JobNumber);
        await Assert.That(new PrintJobException(AccessDenied, PurgeKey).JobId).IsEqualTo(0);
        await Assert.That(canceled.JobName).IsEqualTo(Job);
        await Assert.That(canceled.JobId).IsEqualTo(JobNumber);
    }

    /// <summary>Verifies the commit exception keeps the attribute lists it is given and, as in WPF, never stores the object name.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommitExceptionKeepsAttributeLists()
    {
        var committed = new Collection<string> { Committed };
        var failed = new Collection<string> { Failed };
        var empty = new PrintCommitAttributesException(PlainText);
        var lists = new PrintCommitAttributesException(AccessDenied, committed, failed);
        var named = new PrintCommitAttributesException(AccessDenied, PurgeKey, committed, failed, Printer);

        await Assert.That(empty.CommittedAttributesCollection.Count).IsEqualTo(0);
        await Assert.That(empty.FailedAttributesCollection.Count).IsEqualTo(0);
        await Assert.That(lists.CommittedAttributesCollection).IsSameReferenceAs(committed);
        await Assert.That(lists.FailedAttributesCollection).IsSameReferenceAs(failed);
        await Assert.That(lists.HResult).IsEqualTo(AccessDenied);
        await Assert.That(named.CommittedAttributesCollection).IsSameReferenceAs(committed);
        await Assert.That(named.PrintObjectName).IsNull();
    }

    /// <summary>Verifies the exceptions write their own state to serialization data and read it back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SerializationDataCarriesTheExceptionState()
    {
        var queue = Write(new PrintQueueException(AccessDenied, PurgeKey, Printer));
        var server = Write(new PrintServerException(AccessDenied, PurgeKey, Server));
        var job = Write(new PrintJobException(AccessDenied, PurgeKey, Printer, Job, JobNumber));
        var commit = Write(new PrintCommitAttributesException(AccessDenied, [Committed], [Failed]));

        await Assert.That(Read<PrintQueueException>(queue).PrinterName).IsEqualTo(Printer);
        await Assert.That(Read<PrintQueueException>(queue).HResult).IsEqualTo(AccessDenied);
        await Assert.That(Read<PrintServerException>(server).ServerName).IsEqualTo(Server);
        await Assert.That(Read<PrintJobException>(job).JobId).IsEqualTo(JobNumber);
        await Assert.That(Read<PrintCommitAttributesException>(commit).CommittedAttributesCollection[0]).IsEqualTo(Committed);
        await Assert.That(Read<PrintCommitAttributesException>(commit).FailedAttributesCollection[0]).IsEqualTo(Failed);
        await Assert.That(static () => WriteNull(new PrintQueueException())).Throws<ArgumentNullException>();
    }

    /// <summary>Writes an exception to new serialization data.</summary>
    /// <param name="exception">The exception to write.</param>
    /// <returns>The serialization data.</returns>
    [SuppressMessage("Style", "SST1426", Justification = "The serialization contract under test is obsolete; the warnings are disabled without marking the test obsolete.")]
    private static SerializationInfo Write(PrintSystemException exception)
    {
#pragma warning disable SYSLIB0050, SYSLIB0051
        var info = new SerializationInfo(exception.GetType(), new FormatterConverter());
        exception.GetObjectData(info, default);
#pragma warning restore SYSLIB0050, SYSLIB0051
        return info;
    }

    /// <summary>Asks an exception to write itself to missing serialization data.</summary>
    /// <param name="exception">The exception to write.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The serialization contract under test is obsolete; the warnings are disabled without marking the test obsolete.")]
    private static void WriteNull(PrintSystemException exception) =>
#pragma warning disable SYSLIB0050, SYSLIB0051
        exception.GetObjectData(null!, default);
#pragma warning restore SYSLIB0050, SYSLIB0051

    /// <summary>Creates an exception from serialization data through its protected serialization constructor.</summary>
    /// <typeparam name="T">The exception type.</typeparam>
    /// <param name="info">The serialized exception data.</param>
    /// <returns>The exception read from the data.</returns>
    [SuppressMessage("Style", "SST1426", Justification = "The serialization contract under test is obsolete; the warnings are disabled without marking the test obsolete.")]
    private static T Read<T>(SerializationInfo info)
        where T : PrintSystemException
    {
#pragma warning disable SYSLIB0050
        object[] arguments = [info, default(StreamingContext)];
#pragma warning restore SYSLIB0050
        return (T)Activator.CreateInstance(typeof(T), BindingFlags.Instance | BindingFlags.NonPublic, null, arguments, CultureInfo.InvariantCulture)!;
    }
}
