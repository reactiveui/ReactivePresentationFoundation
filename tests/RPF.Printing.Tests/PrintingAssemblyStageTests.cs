// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows.Controls;
using System.Windows.Documents.Serialization;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>Tests that the complete printing assemblies take the place of the first-stage ones.</summary>
public sealed class PrintingAssemblyStageTests
{
    /// <summary>The simple name of the reach assembly.</summary>
    private const string ReachFramework = "ReachFramework";

    /// <summary>The simple name of the printing assembly.</summary>
    private const string SystemPrinting = "System.Printing";

    /// <summary>Verifies the members that need PresentationFramework live in the same assemblies as the first-stage types.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FrameworkMembersLiveInTheCanonicalAssemblies()
    {
        await Assert.That(typeof(XpsDocumentWriter).Assembly).IsSameReferenceAs(typeof(PrintQueue).Assembly);
        await Assert.That(typeof(VisualsToXpsDocument).Assembly).IsSameReferenceAs(typeof(PrintQueue).Assembly);
        await Assert.That(typeof(XpsSerializerFactory).Assembly).IsSameReferenceAs(typeof(PrintTicket).Assembly);
        await Assert.That(typeof(XpsDocument).Assembly).IsSameReferenceAs(typeof(PrintTicket).Assembly);
        await Assert.That(typeof(PrintQueue).Assembly.GetName().Name).IsEqualTo(SystemPrinting);
        await Assert.That(typeof(PrintTicket).Assembly.GetName().Name).IsEqualTo(ReachFramework);
    }

    /// <summary>Verifies the writers derive from the PresentationFramework serialization contracts.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WritersDeriveFromTheFrameworkContracts()
    {
        await Assert.That(typeof(XpsDocumentWriter).BaseType).IsEqualTo(typeof(SerializerWriter));
        await Assert.That(typeof(VisualsToXpsDocument).BaseType).IsEqualTo(typeof(SerializerWriterCollator));
        await Assert.That(typeof(ISerializerFactory).IsAssignableFrom(typeof(XpsSerializerFactory))).IsTrue();
        await Assert.That(typeof(XpsDocument).GetMethod(nameof(XpsDocument.CreateXpsDocumentWriter))!.ReturnType).IsEqualTo(typeof(XpsDocumentWriter));
        await Assert.That(typeof(XpsDocument).GetMethod(nameof(XpsDocument.GetFixedDocumentSequence))).IsNotNull();
    }

    /// <summary>Verifies PresentationFramework, compiled against the first stage, binds to the complete assemblies at run time.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PresentationFrameworkBindsToTheCompleteAssemblies()
    {
        var queueProperty = typeof(PrintDialog).GetProperty(nameof(PrintDialog.PrintQueue))!;
        var ticketProperty = typeof(PrintDialog).GetProperty(nameof(PrintDialog.PrintTicket))!;

        await Assert.That(queueProperty.PropertyType).IsEqualTo(typeof(PrintQueue));
        await Assert.That(queueProperty.PropertyType.Assembly).IsSameReferenceAs(typeof(XpsDocumentWriter).Assembly);
        await Assert.That(ticketProperty.PropertyType.Assembly).IsSameReferenceAs(typeof(XpsSerializerFactory).Assembly);
    }

    /// <summary>Verifies the print dialog has no queue until one is assigned and creates its ticket on demand.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [NotInParallel(nameof(LocalPrintServerTests))]
    public async Task PrintDialogQueueAndTicketDefaults()
    {
        var dialog = new PrintDialog();
        var ticket = dialog.PrintTicket;

        await Assert.That(dialog.PrintQueue).IsNull();
        await Assert.That(ticket).IsNotNull();
        await Assert.That(dialog.PrintTicket).IsSameReferenceAs(ticket);
    }
}
