// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Xps;

namespace System.Printing;

#nullable disable annotations

/// <summary>Adds the members that depend on PresentationFramework types.</summary>
public partial class PrintQueue
{
    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(ref double width, ref double height) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(Double, Double) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(ref PrintDocumentImageableArea documentImageableArea) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(PrintDocumentImageableArea) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <param name="pageRangeSelection">The page range selection.</param>
    /// <param name="pageRange">The page range.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(
        ref PrintDocumentImageableArea documentImageableArea,
        ref PageRangeSelection pageRangeSelection,
        ref PageRange pageRange) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(PrintDocumentImageableArea, PageRangeSelection, PageRange) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(PrintQueue printQueue) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(PrintQueue) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="jobDescription">The job description.</param>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(string jobDescription, ref PrintDocumentImageableArea documentImageableArea) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(String, PrintDocumentImageableArea) is not implemented by RPF yet.");

    /// <summary>Performs the create xps document writer operation.</summary>
    /// <param name="jobDescription">The job description.</param>
    /// <param name="documentImageableArea">The document imageable area.</param>
    /// <param name="pageRangeSelection">The page range selection.</param>
    /// <param name="pageRange">The page range.</param>
    /// <returns>The xps document writer.</returns>
    public static XpsDocumentWriter CreateXpsDocumentWriter(
        string jobDescription,
        ref PrintDocumentImageableArea documentImageableArea,
        ref PageRangeSelection pageRangeSelection,
        ref PageRange pageRange) =>
        throw new NotSupportedException("PrintQueue.CreateXpsDocumentWriter(String, PrintDocumentImageableArea, PageRangeSelection, PageRange) is not implemented by RPF yet.");
}
