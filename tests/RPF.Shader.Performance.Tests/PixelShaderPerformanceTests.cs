// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using RPF.Presentation.Shaders;

namespace RPF.Shader.Performance.Tests;

/// <summary>Measures how long the shader machine takes for a full surface, so that a slowdown shows up.</summary>
[NotInParallel]
public sealed class PixelShaderPerformanceTests
{
    /// <summary>The width of the surface.</summary>
    private const int Width = 1024;

    /// <summary>The height of the surface.</summary>
    private const int Height = 768;

    /// <summary>The edge of the surface that is too small to run in parallel, which measures one processor.</summary>
    private const int SmallEdge = 100;

    /// <summary>The number of nanoseconds in a millisecond.</summary>
    private const double NanosecondsPerMillisecond = 1_000_000;

    /// <summary>The number of timed runs, of which the fastest counts.</summary>
    private const int Runs = 7;

    /// <summary>The longest a full surface run may take on any machine this suite runs on, in milliseconds. The expected time is a small fraction of it.</summary>
    private const double LimitMilliseconds = 1000;

    /// <summary>A colour adjustment shader of twenty instructions that reads one texture.</summary>
    private const string ColorAdjustment = """
ps_2_0
def c0, 0.2126, 0.7152, 0.0722, 0
def c1, 1.1, 0.9, 1.05, 1
def c2, 0.5, 0.5, 0.5, 0
def c3, 0.05, 0.05, 0.05, 0
dcl t0.xy
dcl_2d s0
texld r0, t0, s0
dp3 r1, r0, c0
lrp r2, c2, r1, r0
mul r2, r2, c1
mad r3, r2, c1, c3
add r3, r3, -c3
max r3, r3, c3
min r3, r3, c1
mul r4, r3, r3
mad r4, r4, c2, r3
sub r4, r4, c3
abs r5, r4
frc r6, r5
cmp r6, r4, r6, r5
mul r6, r6, c1
add r6, r6, c3
mov r6.w, r0.w
mov oC0, r6
""";

    /// <summary>A full surface of twenty instructions runs far below the limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullSurfaceShaderRunsQuickly()
    {
        var executor = new PixelShaderExecutor(ShaderBytecodeReader.Parse(ShaderAssembler.Assemble(ColorAdjustment)));
        var input = new byte[Width * Height * ShaderSampler.BytesPerPixel];
        RandomNumberGenerator.Fill(input);
        for (var i = ShaderSampler.BytesPerPixel - 1; i < input.Length; i += ShaderSampler.BytesPerPixel)
        {
            input[i] = byte.MaxValue;
        }

        var samplers = new ShaderSampler[ShaderRegisterFile.SamplerCount];
        samplers[0] = new(input, Width, Height, true);
        var output = new byte[input.Length];
        var constants = new ShaderConstants();
        executor.Execute(constants, samplers, Width, Height, output);
        var fastest = double.MaxValue;
        for (var run = 0; run < Runs; run++)
        {
            var start = Stopwatch.GetTimestamp();
            executor.Execute(constants, samplers, Width, Height, output);
            fastest = Math.Min(fastest, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }

        var small = new byte[SmallEdge * SmallEdge * ShaderSampler.BytesPerPixel];
        var smallSamplers = new ShaderSampler[ShaderRegisterFile.SamplerCount];
        smallSamplers[0] = new(small, SmallEdge, SmallEdge, true);
        var serial = double.MaxValue;
        for (var run = 0; run < Runs; run++)
        {
            var start = Stopwatch.GetTimestamp();
            executor.Execute(constants, smallSamplers, SmallEdge, SmallEdge, small);
            serial = Math.Min(serial, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }

        var nanoseconds = serial * NanosecondsPerMillisecond / (SmallEdge * SmallEdge);
        var report = $"Shader machine: {Width}x{Height} surface, {executor.Program.Code.Length} instructions, fastest of {Runs} runs {fastest:F1} ms, one processor {nanoseconds:F0} ns per pixel";
        if (Environment.GetEnvironmentVariable("RPF_SHADER_PERF_REPORT") is { Length: > 0 } path)
        {
            await File.WriteAllTextAsync(path, $"{report} on {Environment.ProcessorCount} processors.");
        }

        await Assert.That(fastest).IsLessThan(LimitMilliseconds);
        await Assert.That(output[ShaderSampler.BytesPerPixel - 1]).IsEqualTo(input[ShaderSampler.BytesPerPixel - 1]);
    }
}
