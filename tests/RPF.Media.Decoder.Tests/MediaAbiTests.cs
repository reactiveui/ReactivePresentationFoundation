// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Decoder.Tests;

/// <summary>Checks packet layout and command precision without loading native libraries.</summary>
public sealed class MediaAbiTests
{
    /// <summary>The native source-pointer offset.</summary>
    private const long SourceOffset = 16;

    /// <summary>The native opening playback-rate offset.</summary>
    private const long RateOffset = 40;

    /// <summary>The native control-position offset.</summary>
    private const long PositionOffset = 32;

    /// <summary>The native natural display-aspect offset.</summary>
    private const long AspectOffset = 64;

    /// <summary>The fixed UTF8 native event-message offset.</summary>
    private const long MessageOffset = 48;

    /// <summary>The native retained-pixel-address offset.</summary>
    private const long PixelOffset = 88;

    /// <summary>The precision fixture source identity.</summary>
    private const ulong PrecisionGeneration = 123;

    /// <summary>The precision fixture control serial.</summary>
    private const ulong PrecisionSerial = 456;

    /// <summary>The full precision fixture tick count.</summary>
    private const long PrecisionTicks = 1_234_567_890_123;

    /// <summary>The independent mix fixture source identity.</summary>
    private const ulong MixGeneration = 9;

    /// <summary>The independent mix fixture serial.</summary>
    private const ulong MixSerial = 10;

    /// <summary>The independent mix fixture gain.</summary>
    private const double MixVolume = 0.75;

    /// <summary>The independent mix fixture channel balance.</summary>
    private const double MixBalance = -0.5;

    /// <summary>The intentionally unrelated mix-command time in seconds.</summary>
    private const int UnrelatedPositionSeconds = 123;

    /// <summary>The independent mix-command playback rate.</summary>
    private const double UnrelatedRate = 2;

    /// <summary>The synthetic source credential whose disclosure the failure test rejects.</summary>
    private const string SyntheticCredential = "private-token";

    /// <summary>Every size and alignment-sensitive offset matches the frozen native header.</summary>
    /// <returns>Completion of native layout assertions.</returns>
    [Test]
    public async Task PacketLayoutsMatchNativeHeader()
    {
        NativeMethods.ValidateLayouts();
        await Assert.That(Marshal.OffsetOf<NativeOpen>(nameof(NativeOpen.Source)).ToInt64()).IsEqualTo(SourceOffset);
        await Assert.That(Marshal.OffsetOf<NativeOpen>(nameof(NativeOpen.Rate)).ToInt64()).IsEqualTo(RateOffset);
        await Assert.That(Marshal.OffsetOf<NativeCommand>(nameof(NativeCommand.Position)).ToInt64()).IsEqualTo(PositionOffset);
        await Assert.That(Marshal.OffsetOf<NativeState>(nameof(NativeState.DisplayAspect)).ToInt64()).IsEqualTo(AspectOffset);
        await Assert.That(Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.Message)).ToInt64()).IsEqualTo(MessageOffset);
        await Assert.That(Marshal.OffsetOf<NativeFrame>(nameof(NativeFrame.Pixels)).ToInt64()).IsEqualTo(PixelOffset);
    }

    /// <summary>Seek commands preserve full tick precision and distinct source/serial identities.</summary>
    /// <returns>Completion of precision assertions.</returns>
    [Test]
    public async Task SeekCommandPreservesTickPrecision()
    {
        var command = new MediaCommand(
            PrecisionGeneration,
            PrecisionSerial,
            MediaCommandKind.Seek,
            MediaTransport.Pause,
            TimeSpan.FromTicks(PrecisionTicks),
            MediaMix.Default,
            1,
            false);
        var packet = FFmpegMediaSession.ToCommand(in command);
        await Assert.That(packet.SourceGeneration).IsEqualTo(PrecisionGeneration);
        await Assert.That(packet.Serial).IsEqualTo(PrecisionSerial);
        await Assert.That(packet.Kind).IsEqualTo(NativeProtocol.CommandSeek);
        await Assert.That(packet.Position).IsEqualTo(PrecisionTicks);
    }

    /// <summary>Mix commands carry volume, balance and mute independently of time/transport fields.</summary>
    /// <returns>Completion of independent settings assertions.</returns>
    [Test]
    public async Task MixCommandCarriesIndependentSettings()
    {
        var command = new MediaCommand(
            MixGeneration,
            MixSerial,
            MediaCommandKind.Mix,
            MediaTransport.Play,
            TimeSpan.FromSeconds(UnrelatedPositionSeconds),
            new(MixVolume, MixBalance, true),
            UnrelatedRate,
            true);
        var packet = FFmpegMediaSession.ToCommand(in command);
        await Assert.That(packet.Kind).IsEqualTo(NativeProtocol.CommandMix);
        await Assert.That(packet.Value).IsEqualTo(MixVolume);
        await Assert.That(packet.Aux).IsEqualTo(MixBalance);
        await Assert.That(packet.Flag).IsEqualTo(1U);
        await Assert.That(packet.Position).IsEqualTo(0L);
    }

    /// <summary>Only absolute file paths and the HTTP transports reach session lookup.</summary>
    /// <param name="source">The packet payload.</param>
    /// <param name="accepted">Whether an unknown handle should be reported instead of an unsupported source.</param>
    /// <returns>Completion of the assertion.</returns>
    [Test]
    [Arguments("https://example.invalid/clip", true)]
    [Arguments("HTTP://example.invalid/clip", true)]
    [Arguments("ftp://example.invalid/clip", false)]
    [Arguments("relative.asf", false)]
    [Arguments("https://example.invalid/clip\0other", false)]
    public async Task SourceValidationPrecedesSessionLookup(string source, bool accepted)
    {
        var status = OpenWithoutSession(System.Text.Encoding.UTF8.GetBytes(source));
        await Assert.That(status).IsEqualTo(accepted ? NativeMethods.Stale : NativeMethods.Unsupported);
    }

    /// <summary>Unsupported protocols fail without disclosing source credentials.</summary>
    /// <returns>Completion of failure-privacy assertions.</returns>
    [Test]
    public async Task UnsupportedSourceDoesNotEchoCredentials()
    {
        var request = new MediaOpenRequest(
            new Uri($"https://user:{SyntheticCredential}@example.invalid/movie"),
            1,
            MediaTransport.Pause,
            MediaMix.Default,
            1,
            false,
            MediaResourceBudget.Default);
        await using var provider = new FFmpegMediaProvider();
        Exception? failure = null;
        try
        {
            await using var unexpected = await provider.OpenAsync(request, CancellationToken.None);
        }
        catch (Exception error)
        {
            failure = error;
        }

        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(failure!.Message.Contains(SyntheticCredential, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Submits a packet with an unknown handle to test admission without I/O.</summary>
    /// <param name="bytes">The source bytes.</param>
    /// <returns>The native status.</returns>
    private static unsafe uint OpenWithoutSession(byte[] bytes)
    {
        fixed (byte* source = bytes)
        {
            var open = new NativeOpen
            {
                ByteSize = NativeOpen.PacketBytes,
                AbiVersion = NativeMethods.AbiVersion,
                SourceGeneration = 1,
                Source = (nint)source,
                SourceLength = (ulong)bytes.Length,
                DesiredState = NativeProtocol.StatePlaying,
                Rate = 1,
            };
            return NativeMethods.Open(0, ref open);
        }
    }
}
