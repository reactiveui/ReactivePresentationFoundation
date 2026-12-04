// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Shaders;

/// <summary>Runs a precompiled pixel shader over a whole surface, spreading the rows over the available processors.</summary>
internal sealed class PixelShaderExecutor
{
    /// <summary>The smallest number of pixels that is worth running in parallel.</summary>
    private const int ParallelPixelThreshold = 16_384;

    /// <summary>The smallest number of rows that one parallel work item runs.</summary>
    private const int MinimumRowsPerItem = 4;

    /// <summary>The number of work items to create for each processor, so that a slow chunk does not hold up the others.</summary>
    private const int ItemsPerProcessor = 4;

    /// <summary>The shader.</summary>
    private readonly ShaderProgram _program;

    /// <summary>Initializes a new instance of the <see cref="PixelShaderExecutor"/> class.</summary>
    /// <param name="program">The shader.</param>
    internal PixelShaderExecutor(ShaderProgram program) => _program = program;

    /// <summary>Gets the shader.</summary>
    internal ShaderProgram Program => _program;

    /// <summary>Runs the shader for every pixel of a surface.</summary>
    /// <param name="constants">The constants the effect supplies.</param>
    /// <param name="samplers">The bound samplers, indexed by sampler register.</param>
    /// <param name="width">The width of the surface in pixels.</param>
    /// <param name="height">The height of the surface in pixels.</param>
    /// <param name="output">The output pixels, premultiplied, in blue, green, red, alpha byte order.</param>
    internal void Execute(ShaderConstants constants, ShaderSampler[] samplers, int width, int height, byte[] output)
    {
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(samplers);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfLessThan(output.LongLength, (long)width * height * ShaderSampler.BytesPerPixel);
        var job = new Job(_program, constants, samplers, width, height, output);
        if ((long)width * height < ParallelPixelThreshold)
        {
            job.RunRows(0, height);
            return;
        }

        var rowsPerItem = Math.Max(MinimumRowsPerItem, height / (Environment.ProcessorCount * ItemsPerProcessor));
        var items = (height + rowsPerItem - 1) / rowsPerItem;
        job.RowsPerItem = rowsPerItem;
        _ = Parallel.For(0, items, job.RunItem);
    }

    /// <summary>The state that the parallel work items of one execution share.</summary>
    private sealed class Job
    {
        /// <summary>The shader.</summary>
        private readonly ShaderProgram _program;

        /// <summary>The constants the effect supplies.</summary>
        private readonly ShaderConstants _constants;

        /// <summary>The bound samplers.</summary>
        private readonly ShaderSampler[] _samplers;

        /// <summary>The width of the surface.</summary>
        private readonly int _width;

        /// <summary>The height of the surface.</summary>
        private readonly int _height;

        /// <summary>The output pixels.</summary>
        private readonly byte[] _output;

        /// <summary>Initializes a new instance of the <see cref="Job"/> class.</summary>
        /// <param name="program">The shader.</param>
        /// <param name="constants">The constants the effect supplies.</param>
        /// <param name="samplers">The bound samplers.</param>
        /// <param name="width">The width of the surface.</param>
        /// <param name="height">The height of the surface.</param>
        /// <param name="output">The output pixels.</param>
        internal Job(ShaderProgram program, ShaderConstants constants, ShaderSampler[] samplers, int width, int height, byte[] output)
        {
            _program = program;
            _constants = constants;
            _samplers = samplers;
            _width = width;
            _height = height;
            _output = output;
        }

        /// <summary>Gets or sets the number of rows that one work item runs.</summary>
        internal int RowsPerItem { get; set; }

        /// <summary>Runs one parallel work item.</summary>
        /// <param name="item">The index of the work item.</param>
        internal void RunItem(int item)
        {
            var first = item * RowsPerItem;
            RunRows(first, Math.Min(_height, first + RowsPerItem));
        }

        /// <summary>Runs a range of rows on a machine of its own.</summary>
        /// <param name="first">The first row.</param>
        /// <param name="end">The row after the last one.</param>
        internal void RunRows(int first, int end)
        {
            if (_program.UsesDerivatives)
            {
                ShaderQuad.RenderRows(_program, _constants, _samplers, _width, (first, end, _height), _output);
                return;
            }

            new ShaderMachine(_program, _constants, _samplers, _width).RenderRows(first, end, _height, _output);
        }
    }
}
