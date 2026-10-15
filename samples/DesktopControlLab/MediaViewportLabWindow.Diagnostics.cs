// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace DesktopControlLab;

/// <summary>Samples genuine process and owner-thread counters outside retained rendering.</summary>
public sealed partial class MediaViewportLabWindow
{
    /// <summary>The exact invariant counter display template.</summary>
    private static readonly CompositeFormat MetricsFormat = CompositeFormat.Parse(
        "Since load: UI thread {0} allocated {1:N1} KiB; approximate process managed allocation {2:N1} KiB; " +
        "managed heap sample {3:N1} MiB; process resident sample {4:N1} MiB; gen 0 collections +{5}.");

    /// <summary>Samples before formatting so counter collection never runs in OnRender.</summary>
    private void SampleCounters()
    {
        var threadBytes = GC.GetAllocatedBytesForCurrentThread() - _threadAllocatedBaseline;
        var processBytes = GC.GetTotalAllocatedBytes(false) - _processAllocatedBaseline;
        var managedBytes = GC.GetTotalMemory(false);
        var collections = GC.CollectionCount(0) - _collectionBaseline;
        _process.Refresh();
        var residentBytes = _process.WorkingSet64;
        _metrics.Text = string.Format(
            CultureInfo.InvariantCulture,
            MetricsFormat,
            _uiThreadId,
            threadBytes / (double)BytesPerKibibyte,
            processBytes / (double)BytesPerKibibyte,
            managedBytes / (double)BytesPerMebibyte,
            residentBytes / (double)BytesPerMebibyte,
            collections);
    }

    /// <summary>Reads only an explicitly supplied genuine backend observation and preserves callback failures as text.</summary>
    private void AppendBackendObservation()
    {
        if (ReadBackendObservation is not { } read)
        {
            return;
        }

        try
        {
            _metrics.Text += $"\n{read()}";
        }
        catch (Exception error)
        {
            _metrics.Text += $"\nBackend observation failed: {error.Message}";
        }
    }
}
