// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Tools;

namespace RPF.Browser.Servo.Tests;

/// <summary>Checks the guarded Servo framebuffer binding integration.</summary>
public sealed class ServoFramebufferExtensionTests
{
    /// <summary>A minimal source with each required pinned anchor.</summary>
    private const string Fixture = $"{ServoFramebufferExtension.FieldsAnchor}\n{ServoFramebufferExtension.ConstructorAnchor}\n" +
        $"{ServoFramebufferExtension.EarlyReturnAnchor}\n{ServoFramebufferExtension.ReadAnchor}\n{ServoFramebufferExtension.DrawAnchor}\n" +
        $"{ServoFramebufferExtension.MissingChainAnchor}\n";

    /// <summary>Checks that blit validation resolves texture and renderbuffer formats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformIncludesTextureAttachmentFormats()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, ServoFramebufferExtension.AttachmentFormatAnchor);
        await Assert.That(result).Contains("WebGLFramebufferAttachment::Texture { texture, level }");
        await Assert.That(result).Contains("requested_internal_format().as_gl_constant()");
        await Assert.That(result).Contains("WebGLFramebufferAttachment::Renderbuffer(rb)");
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, string.Empty))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks that requested image formats are stored separately from upload formats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformKeepsRequestedTextureFormatsSeparately()
    {
        const string fixture = $"{ServoFramebufferExtension.TextureInitAnchor}\n{ServoFramebufferExtension.TextureMipmapAnchor}\n" +
            $"{ServoFramebufferExtension.TextureStorageAnchor}\n{ServoFramebufferExtension.TextureFieldsAnchor}\n" +
            $"{ServoFramebufferExtension.TextureSetterAnchor}\n{ServoFramebufferExtension.TextureGetterAnchor}";
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.TextureSourcePath, fixture);
        await Assert.That(result).Contains("requested_internal_format: internal_format");
        await Assert.That(result).Contains("requested_internal_format: base_image_info.requested_internal_format");
        await Assert.That(result).Contains("set_requested_internal_format");
        await Assert.That(result).Contains("pub(crate) fn requested_internal_format(&self) -> TexFormat");
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.TextureSourcePath, string.Empty))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks that canvas resize does not overwrite a distinct WebGL 2 read target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformRebindsOnlyTheWebGl2DrawTargetOnResize()
    {
        const string fixture = $"{ServoFramebufferExtension.ReadBindingFieldAnchor}\n{ServoFramebufferExtension.ReadBindingInitAnchor}\n" +
            $"{ServoFramebufferExtension.ReadValidationAnchor}\n{ServoFramebufferExtension.ReadSizeAnchor}\n" +
            $"{ServoFramebufferExtension.CopyFormatAnchor}\n{ServoFramebufferExtension.ResizeDrawAnchor}\n" +
            ServoFramebufferExtension.TextureMetadataAnchor;
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.WebGlSourcePath, fixture);
        await Assert.That(result).Contains("self.webgl_version() == WebGLVersion::WebGL2");
        await Assert.That(result).Contains("WebGL2RenderingContextConstants::DRAW_FRAMEBUFFER");
        await Assert.That(result).Contains("self.bound_read_framebuffer.get()");
        await Assert.That(result).Contains("match self.framebuffer_for_read()");
        await Assert.That(result).Contains("fb.read_buffer()");
        await Assert.That(result).Contains("self.default_read_buffer.get() == constants::NONE");
        await Assert.That(result).Contains("texture.set_requested_internal_format(target, level, internal_format)");
        await Assert.That(result).Contains("constants::FRAMEBUFFER");
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.WebGlSourcePath, string.Empty))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks that WebGL 2 uses the matching framebuffer target for each operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformUsesIndependentWebGl2Targets()
    {
        const string fixture = $"{ServoFramebufferExtension.ReadPixelsAnchor}\n{ServoFramebufferExtension.DrawQueryAnchor}\n" +
            $"{ServoFramebufferExtension.DefaultDrawQueryAnchor}\n{ServoFramebufferExtension.ReadBufferUpdateAnchor}\n" +
            $"{ServoFramebufferExtension.DefaultBlitCheckAnchor}\n{ServoFramebufferExtension.BlitSourceAnchor}\n{ServoFramebufferExtension.BlitDestinationAnchor}\n" +
            ServoFramebufferExtension.BlitOverflowAnchor;
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.WebGl2SourcePath, fixture);
        await Assert.That(result).Contains("let fb_slot = self.base.get_read_framebuffer_slot()");
        await Assert.That(result).Contains("let buffer = match self.base.get_draw_framebuffer_slot().get()");
        await Assert.That(result).Contains("self.default_fb_drawbuffer.get()");
        await Assert.That(result).Contains("self.base.set_default_read_buffer(src)");
        await Assert.That(result).Contains("if dst_fb.is_none() && attributes.antialias");
        await Assert.That(result).Contains("if src_fb.is_none() && attributes.antialias");
        await Assert.That(result).Contains(ServoFramebufferExtension.BlitOverflowAnchor.Replace("InvalidOperation", "InvalidValue", StringComparison.Ordinal));
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.WebGl2SourcePath, string.Empty))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks that both independent targets are captured and restored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformRestoresUserBindingsAfterDefaultRebinding()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.SourcePath, Fixture);
        await Assert.That(result).Contains("read_framebuffer: Option<gl::NativeFramebuffer>");
        await Assert.That(result).Contains("draw_framebuffer: Option<gl::NativeFramebuffer>");
        await Assert.That(result).Contains("bind_framebuffer(gl::READ_FRAMEBUFFER, self.read_framebuffer)");
        await Assert.That(result).Contains("bind_framebuffer(gl::DRAW_FRAMEBUFFER, self.draw_framebuffer)");
        await Assert.That(result).Contains("read_buffer: gl.get_parameter_i32(gl::READ_BUFFER) as u32");
        await Assert.That(result).Contains("draw_buffer: gl.get_parameter_i32(gl::DRAW_BUFFER0) as u32");
        await Assert.That(result).Contains("gl.read_buffer(self.read_buffer)");
        await Assert.That(result).Contains("gl.draw_buffers(&[self.draw_buffer])");
        await Assert.That(result).Contains("return Err(format!(\"Failed to find swap chain for {:?}\", context_id))");
        await Assert.That(result).DoesNotContain(ServoFramebufferExtension.EarlyReturnAnchor);
    }

    /// <summary>Checks that unexpected pinned source cannot be silently modified.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformRejectsMissingAndDuplicateAnchors()
    {
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.SourcePath, string.Empty))
            .Throws<InvalidDataException>();
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.SourcePath, Fixture + Fixture))
            .Throws<InvalidDataException>();
        await Assert.That(ServoFramebufferExtension.Transform("other.rs", Fixture)).IsEqualTo(Fixture);
    }
}
