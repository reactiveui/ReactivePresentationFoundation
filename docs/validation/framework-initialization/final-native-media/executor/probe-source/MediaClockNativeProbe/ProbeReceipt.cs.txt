// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using RPF.Media;
using RPF.Media.Rust;
using System.Windows.Media;

namespace MediaClockNativeProbe;

/// <summary>Plain observations only; live clocks, providers and pixel pointers are never serialized.</summary>
internal sealed class ProbeReceipt(ProbeOptions options)
{
    public string Status { get; set; } = "not_completed";
    public string? Failure { get; set; }
    public string Scope { get; } = "Actual headless public media-clock controls and real native video; no audio audibility, physical time-slip, rendering/performance or WPF parity claim.";
    public string NativeLibrary { get; } = options.NativeLibrary;
    public string NativeLibrarySha256 { get; } = ProbeOptions.Hash(options.NativeLibrary);
    public string Fixture { get; } = options.Fixture;
    public string FixtureSha256 { get; } = ProbeOptions.Hash(options.Fixture);
    public string Runtime { get; } = RuntimeInformation.FrameworkDescription;
    public string OperatingSystem { get; } = RuntimeInformation.OSDescription;
    public string Architecture { get; } = RuntimeInformation.ProcessArchitecture.ToString();
    public bool? LinuxAudioDeviceDirectoryPresent { get; } = System.OperatingSystem.IsLinux() ? Directory.Exists("/dev/snd") : null;
    public Dictionary<string, string> ActualManagedAssemblySha256 { get; } = new()
    {
        ["mediaProvider"] = ProbeOptions.Hash(typeof(RustMediaProvider).Assembly.Location),
        ["presentationCore"] = ProbeOptions.Hash(typeof(MediaPlayer).Assembly.Location),
        ["windowsBase"] = ProbeOptions.Hash(typeof(System.Windows.Threading.Dispatcher).Assembly.Location),
    };
    public List<PhaseObservation> Phases { get; } = [];
    public int? ActorThreadsBefore { get; set; }
    public int? ActorThreadsWhileOpen { get; set; }
    public int? ActorThreadsAfterDispose { get; set; }
    public int? DecoderThreadsBefore { get; set; }
    public int? DecoderThreadsWhileOpen { get; set; }
    public int? DecoderThreadsAfter { get; set; }
    public string NativeWorkerRetirement { get; set; } = "Not yet observed.";
    public long? NaturalDurationTicks { get; set; }
    public bool ForeignPlayerReadRejected { get; set; }
    public bool ForeignClockControlRejected { get; set; }
    public bool RetainedBytesAfterClose { get; set; }
    public bool RetainedBytesAfterShutdown { get; set; }
    public bool RetainedBytesAfterActorDispose { get; set; }
    public bool OwnerShutdownClosedSource { get; set; }
    public int DrawingInvalidations { get; set; }
    public string RateScope { get; } = "Requested positive rate is recorded separately from actual native position/frame progress; the public player does not expose an exact native rate-acknowledgement field.";
    public string PixelScope { get; } = "SHA256 of the first up-to-64 real lease bytes proves marker lifetime; this is not a full-image color or raster comparison.";
    public string NativeBuildScope { get; } = "Features/native source/dependency revision are not inferred from a filename; pair the supplied module hash with its actual external build manifest.";
}

internal sealed record PhaseObservation(string Phase, long PositionTicks, string ClockState, long? LogicalClockTicks, double RequestedRate, FrameObservation? Frame);
internal sealed record FrameObservation(MediaFrameDescriptor Descriptor, string MarkerSha256);

internal static class ProbeChecks
{
    // Linux comm contains at most fifteen characters of the production Rust worker name rpf-media-decode.
    private const string DecoderTaskComm = "rpf-media-decod";

    internal static void Require(bool valid, string message)
    {
        if (!valid)
        {
            throw new InvalidOperationException(message);
        }
    }

    internal static FrameObservation Frame(IMediaFrameLease lease)
    {
        var descriptor = lease.Descriptor;
        descriptor.Validate(MediaResourceBudget.Default.VideoBytes);
        Require(lease.PixelAddress != 0 && descriptor.Sequence != 0, "The actual native frame has no protected allocation or sequence.");
        var length = checked((int)Math.Min(descriptor.ByteLength, ProbeOptions.MarkerBytes));
        var bytes = new byte[length];
        Marshal.Copy(lease.PixelAddress, bytes, 0, length);
        Require(bytes.Any(static item => item != 0), "The sampled real RGBA lease contains only zero bytes.");
        return new(descriptor, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
    }

    internal static int? DecoderThreads()
    {
        if (!System.OperatingSystem.IsLinux() || !Directory.Exists("/proc/self/task"))
        {
            return null;
        }

        var count = 0;
        foreach (var directory in Directory.EnumerateDirectories("/proc/self/task"))
        {
            try
            {
                if (File.ReadAllText(Path.Combine(directory, "comm")).Trim() == DecoderTaskComm)
                {
                    count++;
                }
            }
            catch (FileNotFoundException)
            {
                // A genuine task can retire between enumeration and reading its name.
            }
            catch (DirectoryNotFoundException)
            {
                // A genuine task can retire between enumeration and reading its name.
            }
        }

        return count;
    }
}

