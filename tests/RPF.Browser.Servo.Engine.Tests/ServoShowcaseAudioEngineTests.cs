// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using OperationsDashboard.App;

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks the browser showcase audio controls in the real script engine.</summary>
[NotInParallel]
public sealed class ServoShowcaseAudioEngineTests
{
    /// <summary>The completed navigation status.</summary>
    private const int LoadComplete = 2;

    /// <summary>The interval between engine pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The local viewport width.</summary>
    private const int ViewportWidth = 320;

    /// <summary>The local viewport height.</summary>
    private const int ViewportHeight = 240;

    /// <summary>The maximum optional period for observing actual audio output.</summary>
    private const int MaximumObservationSeconds = 20;

    /// <summary>The load deadline.</summary>
    private static readonly TimeSpan LoadTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The script execution deadline.</summary>
    private static readonly TimeSpan ScriptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Checks asynchronous start, failure, cancellation, and restart state transitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToneStatusTracksResumeAndCancellation()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => RunToneScenario(false));
        await Assert.That(result).IsEqualTo("starting:starting:running:stopped:starting:stopped:stopped:starting:failed:starting:suspended:starting:running:stopped");
    }

    /// <summary>Checks a real audio context reaches running and can be stopped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RealToneContextStartsAndStops()
    {
        var result = await ServoEngineThread.InvokeAsync(static () => RunToneScenario(true));
        await Assert.That(result).IsEqualTo("running:stopped");
    }

    /// <summary>Checks the optional audio observation duration.</summary>
    /// <param name="value">The environment value.</param>
    /// <param name="expected">The expected duration in seconds.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, 0)]
    [Arguments("0", 0)]
    [Arguments("2", 2)]
    [Arguments("20", 20)]
    public async Task ObservationDurationAcceptsBoundedSeconds(string? value, int expected) =>
        await Assert.That(ParseObservationSeconds(value)).IsEqualTo(expected);

    /// <summary>Rejects invalid observation durations.</summary>
    /// <param name="value">The invalid environment value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("-1")]
    [Arguments("21")]
    [Arguments("invalid")]
    public async Task ObservationDurationRejectsInvalidValues(string value) =>
        await Assert.That(() => ParseObservationSeconds(value)).Throws<ArgumentException>();

    /// <summary>Loads the actual showcase document and drives controlled audio context outcomes.</summary>
    /// <param name="realAudio">Whether to use the real audio backend.</param>
    /// <returns>The observed sequence of states.</returns>
    private static string? RunToneScenario(bool realAudio)
    {
        var enginePath = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(enginePath) || !Path.IsPathFullyQualified(enginePath))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the absolute real Servo engine library path.");
        }

        var path = Path.Combine(Path.GetTempPath(), $"rpf-showcase-audio-{Guid.NewGuid():N}.html");
        try
        {
            File.WriteAllText(path, BrowserMediaFixture.Html);
            using var session = new ServoBrowserSession(enginePath, ViewportWidth, ViewportHeight);
            var uri = new Uri(path);
            session.Load(uri);
            var started = Stopwatch.GetTimestamp();
            while (session.NativeLoadStatus != LoadComplete || session.CurrentUri != uri)
            {
                if (Stopwatch.GetElapsedTime(started) >= LoadTimeout)
                {
                    throw new TimeoutException("The browser media fixture did not finish loading.");
                }

                session.Pump();
                Thread.Sleep(PumpIntervalMilliseconds);
            }

            if (realAudio)
            {
                return ReadRealTone(session);
            }

            const string Scenario = """
                (()=>{var resolve,reject;window.AudioContext=function(){this.state='suspended';this.destination={};
                this.createOscillator=function(){return {frequency:{},connect:function(){},start:function(){},stop:function(){},disconnect:function(){}}};
                this.createGain=function(){return {gain:{},connect:function(){},disconnect:function(){}}};
                this.resume=function(){return {then:function(ok,fail){resolve=ok;reject=fail;}}};};
                var states=[];states.push(startTone(),startTone());audioContext.state='running';resolve();states.push(toneState(),stopTone());
                audioContext.state='suspended';states.push(startTone(),stopTone());resolve();states.push(toneState());
                states.push(startTone());reject({message:'denied'});states.push(toneState());
                states.push(startTone());resolve();states.push(toneState(),startTone());audioContext.state='running';resolve();
                states.push(toneState(),stopTone());return states.join(':');})()
                """;
            return session.EvaluateJavaScript(Scenario, ScriptTimeout).Text;
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Waits for the real audio context to start and stops the oscillator.</summary>
    /// <param name="session">The browser session.</param>
    /// <returns>The final start and stop states.</returns>
    private static string ReadRealTone(ServoBrowserSession session)
    {
        var state = session.EvaluateJavaScript("startTone()", ScriptTimeout).Text;
        var started = Stopwatch.GetTimestamp();
        while (state == "starting" && Stopwatch.GetElapsedTime(started) < LoadTimeout)
        {
            session.Pump();
            Thread.Sleep(PumpIntervalMilliseconds);
            state = session.EvaluateJavaScript("toneState()", ScriptTimeout).Text;
        }

        var seconds = ParseObservationSeconds(Environment.GetEnvironmentVariable("RPF_SERVO_AUDIO_OBSERVE_SECONDS"));
        if (state == "running" && seconds > 0)
        {
            var observationStart = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(observationStart) < TimeSpan.FromSeconds(seconds) && state == "running")
            {
                session.Pump();
                Thread.Sleep(PumpIntervalMilliseconds);
                state = session.EvaluateJavaScript("toneState()", ScriptTimeout).Text;
            }
        }

        var stopped = session.EvaluateJavaScript("stopTone()", ScriptTimeout).Text;
        return $"{state}:{stopped}";
    }

    /// <summary>Parses the bounded duration for external audio observation.</summary>
    /// <param name="value">The optional duration.</param>
    /// <returns>The duration in seconds.</returns>
    private static int ParseObservationSeconds(string? value)
    {
        if (value is null)
        {
            return 0;
        }

        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds > MaximumObservationSeconds)
        {
            throw new ArgumentException($"Audio observation duration must be between 0 and {MaximumObservationSeconds} seconds.", nameof(value));
        }

        return seconds;
    }
}
