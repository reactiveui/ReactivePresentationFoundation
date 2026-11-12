// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the xps serialization manager.</summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
public class XpsSerializationManager : PackageSerializationManager
{
    /// <summary>Stores the subscribers of the xps serialization print ticket required event.</summary>
    private XpsSerializationPrintTicketRequiredEventHandler _xpsSerializationPrintTicketRequired;

    /// <summary>Stores the subscribers of the xps serialization progress changed event.</summary>
    private XpsSerializationProgressChangedEventHandler _xpsSerializationProgressChanged;

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManager"/> class.</summary>
    /// <param name="packagingPolicy">The packaging policy.</param>
    /// <param name="batchMode">The batch mode.</param>
    public XpsSerializationManager(BasePackagingPolicy packagingPolicy, bool batchMode)
    {
    }

    /// <summary>Occurs when the xps serialization print ticket required event is raised.</summary>
    public event XpsSerializationPrintTicketRequiredEventHandler XpsSerializationPrintTicketRequired
    {
        add => _xpsSerializationPrintTicketRequired += value;
        remove => _xpsSerializationPrintTicketRequired -= value;
    }

    /// <summary>Occurs when the xps serialization progress changed event is raised.</summary>
    public event XpsSerializationProgressChangedEventHandler XpsSerializationProgressChanged
    {
        add => _xpsSerializationProgressChanged += value;
        remove => _xpsSerializationProgressChanged -= value;
    }

    /// <summary>Gets a value indicating whether is batch mode applies.</summary>
    public bool IsBatchMode { get; }

    /// <summary>Performs the commit operation.</summary>
    public virtual void Commit() => throw new NotSupportedException("XpsSerializationManager.Commit is not implemented by RPF yet.");

    /// <summary>Performs the save as xaml operation.</summary>
    /// <param name="serializedObject">The serialized object.</param>
    public override void SaveAsXaml(object serializedObject) => throw new NotSupportedException("XpsSerializationManager.SaveAsXaml is not implemented by RPF yet.");

    /// <summary>Sets the font subsetting count policy.</summary>
    /// <param name="countPolicy">The count policy.</param>
    public void SetFontSubsettingCountPolicy(int countPolicy) =>
        throw new NotSupportedException("XpsSerializationManager.SetFontSubsettingCountPolicy is not implemented by RPF yet.");

    /// <summary>Sets the font subsetting policy.</summary>
    /// <param name="policy">The policy.</param>
    public void SetFontSubsettingPolicy(FontSubsetterCommitPolicies policy) =>
        throw new NotSupportedException("XpsSerializationManager.SetFontSubsettingPolicy is not implemented by RPF yet.");
}
