// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsSerializationManager.cs.
using System.Diagnostics.CodeAnalysis;
using System.Printing;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Serializes a fixed document sequence, a fixed document, a fixed page, a document paginator or a visual as XPS parts, which it writes
/// through a packaging policy. An object below the level of a sequence is wrapped in the sequence, document and page it needs.
/// </summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
public partial class XpsSerializationManager : PackageSerializationManager
{
    /// <summary>The policy the parts are written through.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The caller owns the packaging policy; as in WPF the manager only writes through it.")]
    private readonly BasePackagingPolicy _policy;

    /// <summary>The writer of the document objects; null in the first-stage assembly, which cannot serialize.</summary>
    private readonly IXpsSerializationEngine _engine;

    /// <summary>Stores the subscribers of the print ticket event.</summary>
    private XpsSerializationPrintTicketRequiredEventHandler _xpsSerializationPrintTicketRequired;

    /// <summary>Stores the subscribers of the progress event.</summary>
    private XpsSerializationProgressChangedEventHandler _xpsSerializationProgressChanged;

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManager"/> class.</summary>
    /// <param name="packagingPolicy">The policy the parts are written through.</param>
    /// <param name="batchMode">True to write every saved visual as a page of one document, which <see cref="Commit"/> completes.</param>
    public XpsSerializationManager(BasePackagingPolicy packagingPolicy, bool batchMode)
    {
        ArgumentNullException.ThrowIfNull(packagingPolicy);
        _policy = packagingPolicy;
        IsBatchMode = batchMode;
        _engine = CreateEngine();
    }

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManager"/> class that hands its pages to a sink instead of writing XPS parts.</summary>
    /// <param name="pageSink">The sink the pages go to.</param>
    /// <param name="batchMode">Whether every saved visual becomes a page of one document.</param>
    internal XpsSerializationManager(IPrintPageSink pageSink, bool batchMode)
    {
        PageSink = pageSink;
        IsBatchMode = batchMode;
        _engine = CreateEngine();
    }

    /// <summary>Occurs before a sequence, a document or a page is written, so a handler can supply its print ticket.</summary>
    public event XpsSerializationPrintTicketRequiredEventHandler XpsSerializationPrintTicketRequired
    {
        add => _xpsSerializationPrintTicketRequired += value;
        remove => _xpsSerializationPrintTicketRequired -= value;
    }

    /// <summary>Occurs when a page, a document or the sequence has been written.</summary>
    public event XpsSerializationProgressChangedEventHandler XpsSerializationProgressChanged
    {
        add => _xpsSerializationProgressChanged += value;
        remove => _xpsSerializationProgressChanged -= value;
    }

    /// <summary>Gets a value indicating whether every saved visual becomes a page of one document.</summary>
    public bool IsBatchMode { get; }

    /// <summary>Gets the policy the parts are written through.</summary>
    internal BasePackagingPolicy PackagingPolicy => _policy;

    /// <summary>Gets the sink the pages go to; null for a manager that writes XPS parts.</summary>
    internal IPrintPageSink PageSink { get; }

    /// <summary>Gets a value indicating whether the parts that wrap the saved objects are open.</summary>
    private protected bool IsSimulating => _engine?.IsSimulating == true;

    /// <summary>Gets the writer of the document objects.</summary>
    /// <exception cref="NotSupportedException">The assembly is the first-stage ReachFramework, which has no writer.</exception>
    private IXpsSerializationEngine Engine => _engine ?? throw new NotSupportedException(XpsSerializationMessages.CompleteAssemblyRequired);

    /// <summary>Completes the document and the sequence of a batch. Nothing happens outside batch mode or before the first visual is saved.</summary>
    public virtual void Commit() => _engine?.Commit();

    /// <summary>Serializes an object.</summary>
    /// <param name="serializedObject">
    /// A fixed document sequence, a fixed document, a fixed page, a document paginator or a visual; in batch mode a visual other than a
    /// fixed page.
    /// </param>
    /// <exception cref="XpsSerializationException">The object is of a kind that cannot be serialized.</exception>
    public override void SaveAsXaml(object serializedObject)
    {
        using var steps = BeginSave(serializedObject);
        while (steps.MoveNext())
        {
            // Each step writes one page.
        }
    }

    /// <summary>Sets the number of pages or documents after which the font subsets are committed.</summary>
    /// <param name="countPolicy">The number of pages or documents.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count is less than one, or not one while fonts are committed for the whole sequence.</exception>
    public void SetFontSubsettingCountPolicy(int countPolicy) => Engine.SetFontSubsettingCountPolicy(countPolicy);

    /// <summary>Sets the part boundary at which the font subsets are committed.</summary>
    /// <param name="policy">The boundary: every page, every document or the whole sequence.</param>
    /// <exception cref="ArgumentOutOfRangeException">The whole sequence is chosen while the count is not one.</exception>
    public void SetFontSubsettingPolicy(FontSubsetterCommitPolicies policy) => Engine.SetFontSubsettingPolicy(policy);

    /// <summary>Asks the print ticket event for the print ticket of a part.</summary>
    /// <param name="level">The level of the part.</param>
    /// <returns>The print ticket a handler supplied, or null.</returns>
    internal PrintTicket RequestPrintTicket(PrintTicketLevel level)
    {
        if (_xpsSerializationPrintTicketRequired is not { } handler)
        {
            return null;
        }

        var e = new XpsSerializationPrintTicketRequiredEventArgs(level, 0);
        handler(this, e);
        return e.PrintTicket;
    }

    /// <summary>Raises the progress event.</summary>
    /// <param name="level">The level of the part that was written.</param>
    internal void ReportProgress(XpsWritingProgressChangeLevel level) => _xpsSerializationProgressChanged?.Invoke(this, new(level, 0, 0, null));

    /// <summary>Checks an object, opens the parts that wrap it and returns the steps that serialize it.</summary>
    /// <param name="serializedObject">The object to serialize.</param>
    /// <returns>The steps. Each step writes one page; the last one closes the parts that are complete.</returns>
    /// <exception cref="XpsSerializationException">The object is of a kind that cannot be serialized.</exception>
    private protected IEnumerator<bool> BeginSave(object serializedObject)
    {
        ArgumentNullException.ThrowIfNull(serializedObject);
        return Engine.BeginSave(serializedObject);
    }

    /// <summary>Creates the writer of the document objects. Each stage of the assembly implements this in a file of its own.</summary>
    /// <returns>The writer, or null in the first-stage assembly.</returns>
    private partial IXpsSerializationEngine CreateEngine();
}
