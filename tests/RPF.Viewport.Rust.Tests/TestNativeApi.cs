// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust.Tests;

/// <summary>Records real adapter call ordering/threading and leases without claiming GPU pixels.</summary>
internal sealed partial class TestNativeApi : INativeViewportApi, IDisposable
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

    /// <summary>Gets the controllable logical-context retirement completion barrier.</summary>
    internal ManualResetEventSlim RetirementAllowed { get; } = new(true);

    /// <summary>Gets or sets whether material upload fails for failure propagation tests.</summary>
    internal bool FailMaterial { get; set; }

    /// <summary>Gets or sets whether completed metadata intentionally violates the version contract.</summary>
    internal bool InvalidImageHeader { get; set; }

    /// <summary>Gets completed mesh uploads.</summary>
    internal int MeshUploads => Volatile.Read(ref _meshUploads);

    /// <summary>Gets completed material uploads.</summary>
    internal int MaterialUploads => Volatile.Read(ref _materialUploads);

    /// <summary>Gets actual adapter render calls.</summary>
    internal int RenderCalls => Volatile.Read(ref _renderCalls);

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
