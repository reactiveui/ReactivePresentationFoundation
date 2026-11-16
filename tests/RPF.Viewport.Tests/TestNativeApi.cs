// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Records real adapter call ordering/threading and leases without claiming GPU pixels.</summary>
internal sealed partial class TestNativeApi : INativeViewportApi, IExtendedMaterialViewportApi, IDisposable
{
    /// <summary>Defines full capabilities for the retained viewport.</summary>
    private const uint FullCapabilities = 511;

    /// <summary>Defines cpu device for the retained viewport.</summary>
    private const uint CpuDevice = 4;

    /// <summary>Defines native failure for the retained viewport.</summary>
    private const int NativeFailure = -10;

    /// <summary>Defines initial identity for the retained viewport.</summary>
    private const ulong InitialIdentity = 1;

    /// <summary>Stores targets for the retained viewport.</summary>
    private readonly Dictionary<ulong, TestNativeTarget> _targets = [];

    /// <summary>Stores frames for the retained viewport.</summary>
    private readonly ConcurrentDictionary<ulong, TestNativeFrame> _frames = [];

    /// <summary>Stores next for the retained viewport.</summary>
    private ulong _next = InitialIdentity;

    /// <summary>Stores context for the retained viewport.</summary>
    private ulong _context;

    /// <summary>Stores generation for the retained viewport.</summary>
    private ulong _generation;

    /// <summary>Stores mesh uploads for the retained viewport.</summary>
    private int _meshUploads;

    /// <summary>Stores material uploads for the retained viewport.</summary>
    private int _materialUploads;

    /// <summary>Stores render calls for the retained viewport.</summary>
    private int _renderCalls;

    /// <summary>Stores released frames for the retained viewport.</summary>
    private int _releasedFrames;

    /// <summary>Stores destroyed contexts for the retained viewport.</summary>
    private int _destroyedContexts;

    /// <summary>Stores last upserts for the retained viewport.</summary>
    private int _lastUpserts;

    /// <summary>Stores the greatest number of live native frame allocations.</summary>
    private int _peakFrames;

    /// <summary>Stores the most recently transferred immutable camera revision.</summary>
    private ulong _lastCameraRevision;

    /// <summary>Stores a one-shot original native resource preparation failure.</summary>
    private Exception? _preparationFailure;

    /// <summary>Stores a one-shot original native readback failure.</summary>
    private Exception? _readbackFailure;

    /// <summary>Stores a one-shot native camera preparation failure after target allocation.</summary>
    private Exception? _cameraFailure;

    /// <summary>Stores a one-shot native target retirement failure.</summary>
    private Exception? _retirementFailure;

    /// <summary>Stores attempted native target retirements, including failed attempts.</summary>
    private int _retirementAttempts;

    /// <summary>Stores retired for the retained viewport.</summary>
    private bool _retired;

    /// <summary>Gets recorded OS managed-thread identities for every native-boundary operation.</summary>
    internal ConcurrentQueue<int> CallThreads { get; } = new();

    /// <summary>Gets the controllable startup barrier.</summary>
    internal ManualResetEventSlim CreateAllowed { get; } = new(true);

    /// <summary>Gets the signal that native startup was reached.</summary>
    internal ManualResetEventSlim CreateEntered { get; } = new(false);

    /// <summary>Gets the controllable readback barrier.</summary>
    internal ManualResetEventSlim ReadbackAllowed { get; } = new(true);

    /// <summary>Gets or sets an optional actor-thread readback readiness handshake.</summary>
    internal Func<ulong, bool>? ReadbackReady { get; set; }

    /// <summary>Gets the controllable logical-context retirement completion barrier.</summary>
    internal ManualResetEventSlim RetirementAllowed { get; } = new(true);

    /// <summary>Gets or sets whether material upload fails for failure propagation tests.</summary>
    internal bool FailMaterial { get; set; }

    /// <summary>Gets or sets whether completed metadata intentionally violates the version contract.</summary>
    internal bool InvalidImageHeader { get; set; }

    /// <summary>Gets or sets an original one-shot failure thrown by the next ready native readback.</summary>
    internal Exception? ReadbackFailure { get => Volatile.Read(ref _readbackFailure); set => Volatile.Write(ref _readbackFailure, value); }

    /// <summary>Gets or sets an original one-shot material preparation failure.</summary>
    internal Exception? PreparationFailure { get => Volatile.Read(ref _preparationFailure); set => Volatile.Write(ref _preparationFailure, value); }

    /// <summary>Gets or sets an original one-shot camera preparation failure.</summary>
    internal Exception? CameraFailure { get => Volatile.Read(ref _cameraFailure); set => Volatile.Write(ref _cameraFailure, value); }

    /// <summary>Gets or sets an original one-shot target retirement failure.</summary>
    internal Exception? RetirementFailure { get => Volatile.Read(ref _retirementFailure); set => Volatile.Write(ref _retirementFailure, value); }

    /// <summary>Gets actual target retirement attempts, including failed attempts.</summary>
    internal int RetirementAttempts => Volatile.Read(ref _retirementAttempts);

    /// <summary>Gets completed mesh uploads.</summary>
    internal int MeshUploads => Volatile.Read(ref _meshUploads);

    /// <summary>Gets completed material uploads.</summary>
    internal int MaterialUploads => Volatile.Read(ref _materialUploads);

    /// <summary>Gets actual adapter render calls.</summary>
    internal int RenderCalls => Volatile.Read(ref _renderCalls);

    /// <summary>Gets the greatest number of simultaneously live native frame allocations.</summary>
    internal int PeakFrames => Volatile.Read(ref _peakFrames);

    /// <summary>Gets the most recently transferred camera revision.</summary>
    internal ulong LastCameraRevision => Volatile.Read(ref _lastCameraRevision);

    /// <summary>Gets unique retired native test allocations.</summary>
    internal int ReleasedFrames => Volatile.Read(ref _releasedFrames);

    /// <summary>Gets logical context destructions.</summary>
    internal int DestroyedContexts => Volatile.Read(ref _destroyedContexts);

    /// <summary>Gets the latest transferred upsert count.</summary>
    internal int LastUpserts => Volatile.Read(ref _lastUpserts);

    /// <summary>Gets or sets an unexpected device generation for stale-cache tests.</summary>
    internal ulong ReportedGeneration { get; set; }

    /// <inheritdoc/>
    public int DefaultContext(out NativeContext descriptor)
    {
        Touch();
        descriptor = new() { Header = NativeAbi.Header<NativeContext>() };
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int CreateContext(ref NativeContext descriptor, out ulong context)
    {
        Touch();
        CreateEntered.Set();
        if (!CreateAllowed.Wait(TestViewport.TimeoutMilliseconds))
        {
            context = 0;
            return NativeFailure;
        }

        _context = IncrementHandle();
        _generation++;
        _retired = false;
        context = _context;
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int DestroyContext(ulong context)
    {
        Touch();
        _retired = true;
        _targets.Clear();
        _ = Interlocked.Increment(ref _destroyedContexts);
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int Capabilities(ulong context, out NativeCapabilities capabilities)
    {
        Touch();
        capabilities = new()
        {
            Header = NativeAbi.Header<NativeCapabilities>(), Flags = FullCapabilities, Backend = 1, DeviceKind = CpuDevice,
            DeviceGeneration = ReportedGeneration == 0 ? _generation : ReportedGeneration,
            SubmittedFrames = checked((ulong)_frames.Count), MeshUploadBytes = checked((ulong)MeshUploads), RenderedFrames = checked((ulong)RenderCalls),
        };
        return NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public int Poll(ulong context)
    {
        Touch();
        return _retired && (!RetirementAllowed.IsSet || !_frames.IsEmpty) ? NativeAbi.Pending : NativeAbi.Ok;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        CreateAllowed.Dispose();
        CreateEntered.Dispose();
        ReadbackAllowed.Dispose();
        RetirementAllowed.Dispose();
        foreach (var frame in _frames)
        {
            Marshal.FreeHGlobal(unchecked((nint)frame.Value.Image.Pixels));
        }

        _frames.Clear();
    }

    /// <summary>Allocates the next native identity without allowing wraparound to reuse a handle.</summary>
    /// <returns>The unique identity allocated by this native-boundary fixture.</returns>
    private ulong IncrementHandle()
    {
        var handle = _next;
        _next = checked(_next + 1);
        return handle;
    }

    /// <summary>Records the thread that actually crossed the injected native boundary.</summary>
    private void Touch() => CallThreads.Enqueue(Environment.CurrentManagedThreadId);
}
