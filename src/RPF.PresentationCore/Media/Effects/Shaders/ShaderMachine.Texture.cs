// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Numerics;

namespace RPF.Presentation.Shaders;

/// <summary>The texture instructions of the shader machine.</summary>
internal sealed partial class ShaderMachine
{
    /// <summary>Executes texld, texldl, texldd and texkill.</summary>
    /// <param name="instruction">The instruction.</param>
    private void ExecuteTexture(in ShaderInstruction instruction)
    {
        if (instruction.Opcode == ShaderOpcode.Texkill)
        {
            var coordinate = _file[instruction.Destination.Slot];
            _discarded = coordinate.X < 0 || coordinate.Y < 0 || coordinate.Z < 0;
            return;
        }

        var position = Fetch(instruction.Sources.First);
        ref readonly var sampler = ref _samplers[instruction.Sources.Second.Index];
        Write(in instruction, instruction.Opcode switch
        {
            ShaderOpcode.Texldl => sampler.SampleLevel(position.X, position.Y, position.W),
            ShaderOpcode.Texldd => SampleWithGradients(in instruction, in sampler, position),
            _ => SampleLoad(in instruction, in sampler, position),
        });
    }

    /// <summary>Samples for texld, texldp and texldb.</summary>
    /// <param name="instruction">The instruction, whose control selects projection or a level of detail bias.</param>
    /// <param name="sampler">The sampler.</param>
    /// <param name="position">The coordinate.</param>
    /// <returns>The colour.</returns>
    private Vector4 SampleLoad(in ShaderInstruction instruction, in ShaderSampler sampler, Vector4 position)
    {
        if ((instruction.Control & ShaderTokens.BiasControl) != 0)
        {
            var step = GetPixelStep();
            var level = sampler.GetLevelFromGradients(step.X, 0, 0, step.Y) + position.W;
            return sampler.SampleLevel(position.X, position.Y, level);
        }

        if ((instruction.Control & ShaderTokens.ProjectControl) != 0 && position.W != 0)
        {
            position /= position.W;
        }

        return sampler.Sample(position.X, position.Y);
    }

    /// <summary>Samples for texldd, which selects the level of detail from the gradients its last two sources hold.</summary>
    /// <param name="instruction">The instruction.</param>
    /// <param name="sampler">The sampler.</param>
    /// <param name="position">The coordinate.</param>
    /// <returns>The colour.</returns>
    private Vector4 SampleWithGradients(in ShaderInstruction instruction, in ShaderSampler sampler, Vector4 position)
    {
        var horizontal = Fetch(instruction.Sources.Third);
        var vertical = Fetch(instruction.Sources.Fourth);
        return sampler.SampleLevel(position.X, position.Y, sampler.GetLevelFromGradients(horizontal.X, horizontal.Y, vertical.X, vertical.Y));
    }

    /// <summary>Gets the change of the texture coordinate of the surface for a step of one pixel, which is what the coordinate registers change by.</summary>
    /// <returns>The horizontal and vertical change.</returns>
    private Vector2 GetPixelStep() => new(1F / _width, 1F / _height);
}
