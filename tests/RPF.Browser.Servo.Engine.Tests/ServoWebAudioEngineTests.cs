// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Verifies Web Audio DOM contracts and rendered samples in the actual Servo engine.</summary>
[NotInParallel]
public sealed partial class ServoWebAudioEngineTests
{
    /// <summary>The native engine library path variable.</summary>
    private const string EnginePathVariable = "RPF_SERVO_ENGINE_PATH";

    /// <summary>The JSON result field for finite samples.</summary>
    private const string FiniteKey = "finite";

    /// <summary>The JSON result field for rendered length.</summary>
    private const string LengthKey = "length";

    /// <summary>The JSON result field for rendered samples.</summary>
    private const string SamplesKey = "samples";

    /// <summary>The JSON result field for baseline samples.</summary>
    private const string BaselineKey = "baseline";

    /// <summary>The JSON result field for actual samples.</summary>
    private const string ActualKey = "actual";

    /// <summary>The JSON result field for the left channel.</summary>
    private const string LeftKey = "left";

    /// <summary>The JSON result field for the right channel.</summary>
    private const string RightKey = "right";

    /// <summary>The local fixture viewport extent.</summary>
    private const int ViewportExtent = 64;

    /// <summary>The native completed navigation status.</summary>
    private const int CompletedLoadStatus = 2;

    /// <summary>The event loop polling interval.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The floating point sample comparison tolerance.</summary>
    private const double SampleTolerance = 0.00001;

    /// <summary>The sample rate used by every offline fixture.</summary>
    private const int SampleRate = 48_000;

    /// <summary>The expected stereo channel count.</summary>
    private const int StereoChannelCount = 2;

    /// <summary>The delay fixture's output length.</summary>
    private const int DelayFrameCount = 256;

    /// <summary>The feedback fixture's output length.</summary>
    private const int FeedbackFrameCount = 1_024;

    /// <summary>The delay between feedback echoes, in sample frames.</summary>
    private const int EchoDelayFrames = 128;

    /// <summary>The number of echoes inspected after the input has ended.</summary>
    private const int EchoCount = 7;

    /// <summary>The gain applied on each traversal of the feedback loop.</summary>
    private const double FeedbackGain = 0.5;

    /// <summary>The minimum non-silent steady state compressor output.</summary>
    private const double MinimumCompressedRms = 0.001;

    /// <summary>The largest RMS accepted as attenuated full-scale input.</summary>
    private const double MaximumCompressedRms = 0.8;

    /// <summary>The expected steady-state shaped half-scale input.</summary>
    private const double ShapedHalfScale = 0.25;

    /// <summary>The unshaped input level used to verify null-curve bypass.</summary>
    private const double BypassLevel = 0.5;

    /// <summary>The bounded navigation, script, and offline rendering deadline.</summary>
    private static readonly TimeSpan ScenarioTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Verifies factory defaults, constructor options, and all five mutable compressor parameters.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task DynamicsCompressorFactoryAndConstructorExposeMutableParameters()
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 128, 48000);
            const factory = context.createDynamicsCompressor();
            const names = ['threshold', 'knee', 'ratio', 'attack', 'release'];
            const defaults = names.map(name => {
                const parameter = factory[name];
                return {value: parameter.value, defaultValue: parameter.defaultValue,
                        minValue: parameter.minValue, maxValue: parameter.maxValue,
                        automationRate: parameter.automationRate};
            });
            const reduction = factory.reduction;
            const constructed = new DynamicsCompressorNode(context, {
                threshold: -18, knee: 12, ratio: 4, attack: 0.125, release: 0.5
            });
            const options = names.map(name => constructed[name].value);
            const changed = [-36, 0, 20, 0.0625, 0.25];
            names.forEach((name, index) => { factory[name].value = changed[index]; });
            const mutated = names.map(name => factory[name].value);
            await context.startRendering();
            return {factoryIsNode: factory instanceof DynamicsCompressorNode,
                    constructedIsNode: constructed instanceof DynamicsCompressorNode,
                    defaults, reduction, options, mutated};
            """;
        var result = await RunScenarioAsync(Script);
        double[] defaults = [-24, 30, 12, 0.003, 0.25];
        double[] minimums = [-100, 0, 1, 0, 0];
        double[] maximums = [0, 40, 20, 1, 1];
        double[] options = [-18, 12, 4, 0.125, 0.5];
        double[] mutated = [-36, 0, 20, 0.0625, 0.25];
        await Assert.That(result.GetProperty("factoryIsNode").GetBoolean()).IsTrue();
        await Assert.That(result.GetProperty("constructedIsNode").GetBoolean()).IsTrue();
        await Assert.That(result.GetProperty("reduction").GetDouble()).IsEqualTo(0);
        var parameters = result.GetProperty(nameof(defaults));
        await Assert.That(parameters.GetArrayLength()).IsEqualTo(defaults.Length);
        for (var index = 0; index < defaults.Length; index++)
        {
            var parameter = parameters[index];
            await AssertNearAsync(parameter.GetProperty("value").GetDouble(), defaults[index]);
            await AssertNearAsync(parameter.GetProperty("defaultValue").GetDouble(), defaults[index]);
            await AssertNearAsync(parameter.GetProperty("minValue").GetDouble(), minimums[index]);
            await AssertNearAsync(parameter.GetProperty("maxValue").GetDouble(), maximums[index]);
            await Assert.That(parameter.GetProperty("automationRate").GetString()).IsEqualTo("k-rate");
        }

        await AssertSamplesAsync(result.GetProperty(nameof(options)), options);
        await AssertSamplesAsync(result.GetProperty(nameof(mutated)), mutated);
    }

    /// <summary>Requires a compressor to render finite, nonzero, attenuated full-scale audio.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task DynamicsCompressorOfflineRenderingAttenuatesFullScaleSignal()
    {
        const string Script = """
            async function render(compressed) {
                const context = new OfflineAudioContext(1, 16384, 48000);
                const buffer = context.createBuffer(1, 16384, 48000);
                buffer.getChannelData(0).fill(1);
                const source = context.createBufferSource();
                source.buffer = buffer;
                if (compressed) {
                    const node = context.createDynamicsCompressor();
                    node.threshold.value = -40;
                    node.knee.value = 0;
                    node.ratio.value = 20;
                    node.attack.value = 0;
                    node.release.value = 0.25;
                    source.connect(node);
                    node.connect(context.destination);
                } else {
                    source.connect(context.destination);
                }
                source.start();
                const rendered = await context.startRendering();
                const samples = rendered.getChannelData(0);
                let sum = 0;
                for (let index = 8192; index < 12288; index++) {
                    sum += samples[index] * samples[index];
                }
                return {finite: samples.every(Number.isFinite), rms: Math.sqrt(sum / 4096),
                        length: rendered.length, sampleRate: rendered.sampleRate};
            }
            return {bypass: await render(false), compressed: await render(true)};
            """;
        const int FrameCount = 16_384;
        var result = await RunScenarioAsync(Script);
        var bypass = result.GetProperty("bypass");
        var compressed = result.GetProperty("compressed");
        await Assert.That(bypass.GetProperty(FiniteKey).GetBoolean()).IsTrue();
        await Assert.That(compressed.GetProperty(FiniteKey).GetBoolean()).IsTrue();
        await Assert.That(compressed.GetProperty(LengthKey).GetInt32()).IsEqualTo(FrameCount);
        await Assert.That(compressed.GetProperty("sampleRate").GetInt32()).IsEqualTo(SampleRate);
        await AssertNearAsync(bypass.GetProperty("rms").GetDouble(), 1);
        var rms = compressed.GetProperty("rms").GetDouble();
        await Assert.That(double.IsFinite(rms)).IsTrue();
        await Assert.That(rms).IsGreaterThan(MinimumCompressedRms);
        await Assert.That(rms).IsLessThan(MaximumCompressedRms);
    }

    /// <summary>Verifies a fractional delay preserves independent stereo impulses across both creation paths.</summary>
    /// <param name="useConstructor">Whether the fixture uses the DelayNode constructor.</param>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DelayOfflineRenderingPreservesFractionalStereoImpulse(bool useConstructor)
    {
        const string Script = """
            const context = new OfflineAudioContext({numberOfChannels: 2, length: 256, sampleRate: 48000});
            const buffer = context.createBuffer(2, 16, 48000);
            buffer.getChannelData(0)[0] = 1;
            buffer.getChannelData(1)[7] = -0.5;
            const source = context.createBufferSource();
            source.buffer = buffer;
            const delay = useConstructor
                ? new DelayNode(context, {maxDelayTime: 0.125, delayTime: 64.5 / 48000})
                : context.createDelay(0.125);
            const initialDelay = delay.delayTime.value;
            delay.delayTime.value = 64.5 / 48000;
            source.connect(delay);
            delay.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            return {isNode: delay instanceof DelayNode, initialDelay, maxDelay: delay.delayTime.maxValue,
                    automationRate: delay.delayTime.automationRate, channels: rendered.numberOfChannels,
                    length: rendered.length, sampleRate: rendered.sampleRate,
                    left: Array.from(rendered.getChannelData(0)), right: Array.from(rendered.getChannelData(1))};
            """;
        const double MaximumDelay = 0.125;
        const double FractionalDelayFrames = 64.5;
        const int LeftImpulseFrame = 64;
        const int RightImpulseFrame = 71;
        const double LeftAmplitude = 0.5;
        const double RightAmplitude = -0.25;
        var result = await RunScenarioAsync(SelectCreationPath(Script, useConstructor));
        await Assert.That(result.GetProperty("isNode").GetBoolean()).IsTrue();
        await AssertNearAsync(
            result.GetProperty("initialDelay").GetDouble(),
            useConstructor ? FractionalDelayFrames / SampleRate : 0);
        await AssertNearAsync(result.GetProperty("maxDelay").GetDouble(), MaximumDelay);
        await Assert.That(result.GetProperty("automationRate").GetString()).IsEqualTo("a-rate");
        await Assert.That(result.GetProperty("channels").GetInt32()).IsEqualTo(StereoChannelCount);
        await Assert.That(result.GetProperty(LengthKey).GetInt32()).IsEqualTo(DelayFrameCount);
        await Assert.That(result.GetProperty("sampleRate").GetInt32()).IsEqualTo(SampleRate);
        var left = new double[DelayFrameCount];
        var right = new double[DelayFrameCount];
        left[LeftImpulseFrame] = LeftAmplitude;
        left[LeftImpulseFrame + 1] = LeftAmplitude;
        right[RightImpulseFrame] = RightAmplitude;
        right[RightImpulseFrame + 1] = RightAmplitude;
        await AssertSamplesAsync(result.GetProperty(nameof(left)), left);
        await AssertSamplesAsync(result.GetProperty(nameof(right)), right);
    }

    /// <summary>Requires correctly spaced, decaying feedback echoes after the source ends.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task DelayFeedbackOfflineRenderingProducesDecayingEchoes()
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 1024, 48000);
            const buffer = context.createBuffer(1, 1, 48000);
            buffer.getChannelData(0)[0] = 1;
            const source = context.createBufferSource();
            source.buffer = buffer;
            const delay = context.createDelay(0.125);
            delay.delayTime.value = 128 / 48000;
            const feedback = context.createGain();
            feedback.gain.value = 0.5;
            source.connect(delay);
            delay.connect(context.destination);
            delay.connect(feedback);
            feedback.connect(delay);
            source.start();
            const rendered = await context.startRendering();
            return {samples: Array.from(rendered.getChannelData(0)), length: rendered.length};
            """;
        var result = await RunScenarioAsync(Script);
        await Assert.That(result.GetProperty(LengthKey).GetInt32()).IsEqualTo(FeedbackFrameCount);
        var expected = new double[FeedbackFrameCount];
        for (var echo = 0; echo < EchoCount; echo++)
        {
            expected[(echo + 1) * EchoDelayFrames] = Math.Pow(FeedbackGain, echo);
        }

        await AssertSamplesAsync(result.GetProperty(SamplesKey), expected);
    }

    /// <summary>Verifies curve interpolation, clamping, and isolation from input-array mutation.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task WaveShaperOfflineRenderingUsesCopiedNonlinearCurve()
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 128, 48000);
            const input = [-2, -1, -0.75, -0.5, -0.25, 0, 0.25, 0.5, 0.75, 1, 2];
            const buffer = context.createBuffer(1, 128, 48000);
            buffer.getChannelData(0).set(input);
            const source = context.createBufferSource();
            source.buffer = buffer;
            const node = context.createWaveShaper();
            const defaultCurveIsNull = node.curve === null;
            const defaultOversample = node.oversample;
            const curve = new Float32Array([1, 0.25, 0, 0.25, 1]);
            node.curve = curve;
            curve.fill(99);
            source.connect(node);
            node.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            return {isNode: node instanceof WaveShaperNode, defaultCurveIsNull, defaultOversample,
                    samples: Array.from(rendered.getChannelData(0))};
            """;
        const int FrameCount = 128;
        var result = await RunScenarioAsync(Script);
        await Assert.That(result.GetProperty("isNode").GetBoolean()).IsTrue();
        await Assert.That(result.GetProperty("defaultCurveIsNull").GetBoolean()).IsTrue();
        await Assert.That(result.GetProperty("defaultOversample").GetString()).IsEqualTo("none");
        double[] transformed = [1, 1, 0.625, 0.25, 0.125, 0, 0.125, 0.25, 0.625, 1, 1];
        var expected = new double[FrameCount];
        transformed.CopyTo(expected, 0);
        await AssertSamplesAsync(result.GetProperty(SamplesKey), expected);
    }

    /// <summary>Requires second curve assignment rejection and null-curve bypass.</summary>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    public async Task WaveShaperSecondCurveAssignmentThrowsAndNullCurveBypasses()
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 128, 48000);
            const node = new WaveShaperNode(context, {curve: new Float32Array([1, 0, 1])});
            let replacementError = 'no-exception';
            try { node.curve = new Float32Array([-1, 0, 1]); }
            catch (error) { replacementError = error.name; }
            node.curve = null;
            const curveIsNull = node.curve === null;
            let resetError = 'no-exception';
            try { node.curve = new Float32Array([-1, 0, 1]); }
            catch (error) { resetError = error.name; }
            const buffer = context.createBuffer(1, 128, 48000);
            buffer.getChannelData(0).fill(0.5);
            const source = context.createBufferSource();
            source.buffer = buffer;
            source.connect(node);
            node.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            return {replacementError, resetError, curveIsNull, samples: Array.from(rendered.getChannelData(0))};
            """;
        var result = await RunScenarioAsync(Script);
        await Assert.That(result.GetProperty("replacementError").GetString()).IsEqualTo("InvalidStateError");
        await Assert.That(result.GetProperty("resetError").GetString()).IsEqualTo("InvalidStateError");
        await Assert.That(result.GetProperty("curveIsNull").GetBoolean()).IsTrue();
        foreach (var sample in result.GetProperty(SamplesKey).EnumerateArray())
        {
            await AssertNearAsync(sample.GetDouble(), BypassLevel);
        }
    }

    /// <summary>Verifies mutable oversampling options and finite, transformed audio.</summary>
    /// <param name="oversample">The final oversampling mode used during actual rendering.</param>
    /// <returns>The asynchronous TUnit assertions.</returns>
    [Test]
    [Arguments("none")]
    [Arguments("2x")]
    [Arguments("4x")]
    public async Task WaveShaperOversamplingOfflineRenderingTransformsSignal(string oversample)
    {
        const string Script = """
            const context = new OfflineAudioContext(1, 4096, 48000);
            const node = new WaveShaperNode(context, {
                curve: new Float32Array([1, 0.25, 0, 0.25, 1]), oversample: '2x'
            });
            const initialOversample = node.oversample;
            node.oversample = oversample;
            const buffer = context.createBuffer(1, 4096, 48000);
            buffer.getChannelData(0).fill(-0.5);
            const source = context.createBufferSource();
            source.buffer = buffer;
            source.connect(node);
            node.connect(context.destination);
            source.start();
            const rendered = await context.startRendering();
            const samples = rendered.getChannelData(0);
            return {initialOversample, oversample: node.oversample, finite: samples.every(Number.isFinite),
                    steady: Array.from(samples.slice(2048, 2176))};
            """;
        var result = await RunScenarioAsync($"const oversample = {JsonSerializer.Serialize(oversample)};\n{Script}");
        await Assert.That(result.GetProperty("initialOversample").GetString()).IsEqualTo("2x");
        await Assert.That(result.GetProperty(nameof(oversample)).GetString()).IsEqualTo(oversample);
        await Assert.That(result.GetProperty(FiniteKey).GetBoolean()).IsTrue();
        foreach (var sample in result.GetProperty("steady").EnumerateArray())
        {
            await AssertNearAsync(sample.GetDouble(), ShapedHalfScale);
        }
    }

    /// <summary>Checks each independently rendered sample against its expected value.</summary>
    /// <param name="samples">The real engine sample array.</param>
    /// <param name="expected">The independently specified expected samples.</param>
    /// <returns>The asynchronous TUnit assertions.</returns>
    private static async Task AssertSamplesAsync(JsonElement samples, double[] expected)
    {
        await Assert.That(samples.GetArrayLength()).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            var sample = samples[index].GetDouble();
            await Assert.That(double.IsFinite(sample)).IsTrue().Because($"Sample {index} must be finite.");
            await Assert.That(Math.Abs(sample - expected[index])).IsLessThanOrEqualTo(SampleTolerance)
                .Because($"Sample {index}: expected {expected[index]}, rendered {sample}.");
        }
    }

    /// <summary>Compares single precision engine values with their expected numeric values.</summary>
    /// <param name="actual">The real engine numeric result.</param>
    /// <param name="expected">The independently specified expected value.</param>
    /// <returns>The asynchronous TUnit assertion.</returns>
    private static async Task AssertNearAsync(double actual, double expected) =>
        await Assert.That(Math.Abs(actual - expected)).IsLessThanOrEqualTo(SampleTolerance)
            .Because($"Expected {expected}, rendered {actual}.");

    /// <summary>Declares the selected DOM creation path within a local fixture.</summary>
    /// <param name="script">The scenario body.</param>
    /// <param name="useConstructor">Whether to use the DOM constructor.</param>
    /// <returns>The complete scenario body.</returns>
    private static string SelectCreationPath(string script, bool useConstructor) =>
        $"const useConstructor = {(useConstructor ? "true" : "false")};\n{script}";

    /// <summary>Runs a local asynchronous offline fixture on the native engine owner thread.</summary>
    /// <param name="script">The independently authored asynchronous scenario body.</param>
    /// <returns>The detached JSON scenario result.</returns>
    private static async Task<JsonElement> RunScenarioAsync(string script)
    {
        var json = await ServoEngineThread.InvokeAsync(() => RunScenario(script));
        using var document = JsonDocument.Parse(json);
        await Assert.That(document.RootElement.GetProperty("status").GetString()).IsEqualTo("completed").Because(json);
        return document.RootElement.GetProperty("data").Clone();
    }

    /// <summary>Loads a local HTML page and pumps until its offline promise completes or reports an error.</summary>
    /// <param name="script">The independently authored asynchronous scenario body.</param>
    /// <returns>The primitive JSON text returned by real JavaScript evaluation.</returns>
    private static string RunScenario(string script)
    {
        var enginePath = Environment.GetEnvironmentVariable(EnginePathVariable);
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException($"Set {EnginePathVariable} to the absolute real Servo engine library path.");
        }

        var fixturePath = Path.Combine(Path.GetTempPath(), $"rpf-servo-webaudio-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(fixturePath, CreateFixture(script));
            using var session = new ServoBrowserSession(enginePath, ViewportExtent, ViewportExtent);
            var fixtureUri = new Uri(fixturePath);
            session.Load(fixtureUri);
            PumpUntil(session, () => session.NativeLoadStatus == CompletedLoadStatus && session.CurrentUri == fixtureUri, "local Web Audio fixture load");
            return ReadOfflineResult(session);
        }
        finally
        {
            File.Delete(fixturePath);
        }
    }

    /// <summary>Wraps a local scenario in an asynchronous promise with explicit diagnostic reporting.</summary>
    /// <param name="script">The asynchronous scenario body.</param>
    /// <returns>The independent local HTML fixture.</returns>
    private static string CreateFixture(string script) => $$"""
        <!doctype html><html><head><meta charset="utf-8"></head><body><script>
        window.rpfWebAudioResult = {status: 'pending'};
        function reportFailure(error) {
            window.rpfWebAudioResult = {
                status: 'failed', name: String(error && error.name),
                message: String(error && error.message), stack: String(error && error.stack)
            };
        }
        window.addEventListener('error', event => reportFailure(event.error || new Error(event.message)));
        window.addEventListener('unhandledrejection', event => reportFailure(event.reason));
        (async () => {
        {{script}}
        })().then(data => { window.rpfWebAudioResult = {status: 'completed', data}; }, reportFailure);
        </script></body></html>
        """;

    /// <summary>Reads promise progress through primitive JSON text on the engine owner thread.</summary>
    /// <param name="session">The native owner-thread browser session.</param>
    /// <returns>The completed or failed scenario JSON.</returns>
    private static string ReadOfflineResult(ServoBrowserSession session)
    {
        const string ReadResult = "JSON.stringify(window.rpfWebAudioResult || {status: 'loading'})";
        var started = Stopwatch.GetTimestamp();
        var lastResult = "No JavaScript result was delivered.";
        while (Stopwatch.GetElapsedTime(started) < ScenarioTimeout)
        {
            var task = session.EvaluateJavaScriptAsync(ReadResult);
            PumpUntil(session, () => task.IsCompleted, "Web Audio result evaluation");
            if (!task.IsCompleted)
            {
                throw new InvalidOperationException("The owner loop returned before script evaluation completed.");
            }

            var value = task.GetAwaiter().GetResult();
            if (value.Kind != ServoScriptValueKind.Text)
            {
                throw new InvalidOperationException($"Web Audio JSON evaluation returned {value.Kind} instead of primitive text.");
            }

            lastResult = value.Text;
            using var document = JsonDocument.Parse(lastResult);
            var status = document.RootElement.GetProperty("status").GetString();
            if (status is "completed" or "failed")
            {
                return lastResult;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
            session.Pump();
        }

        throw new TimeoutException($"The real Servo offline audio promise did not complete. Last result: {lastResult}");
    }

    /// <summary>Pumps native tasks until completion under a bounded deadline.</summary>
    /// <param name="session">The owner-thread browser session.</param>
    /// <param name="completed">The synchronous completion predicate.</param>
    /// <param name="stage">The operation described if the deadline expires.</param>
    private static void PumpUntil(ServoBrowserSession session, Func<bool> completed, string stage)
    {
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < ScenarioTimeout)
        {
            session.Pump();
            if (completed())
            {
                return;
            }

            Thread.Sleep(PumpIntervalMilliseconds);
        }

        throw new TimeoutException($"The real Servo engine did not complete {stage}; load status: {session.NativeLoadStatus}.");
    }
}
