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

    /// <summary>The framebuffer anchors for texture image selection and attachment restoration.</summary>
    private const string AttachmentFixture = $"{ServoFramebufferExtension.AttachmentTextureImportAnchor}\n{ServoFramebufferExtension.AttachmentTextureFieldAnchor}\n" +
        $"{ServoFramebufferExtension.AttachmentMethodsAnchor}\n{ServoFramebufferExtension.AttachmentCompletenessAnchor}\n" +
        $"{ServoFramebufferExtension.AttachmentDepthStencilAnchor}\n{ServoFramebufferExtension.AttachmentRootAnchor}\n{ServoFramebufferExtension.AttachmentRestoreAnchor}\n" +
        $"{ServoFramebufferExtension.AttachmentAssignmentAnchor}{ServoFramebufferExtension.AttachmentAssignmentEnd}\n\n            _ => None,\n" +
        $"{ServoFramebufferExtension.AttachmentAssignmentAnchor}{ServoFramebufferExtension.AttachmentAssignmentEnd}\n            _ => None,\n" +
        $"{ServoFramebufferExtension.AttachmentFormatAnchor}\n{ServoFramebufferExtension.AttachmentStatusAnchor}\n" +
        $"{ServoFramebufferExtension.LayerSignatureAnchor}\n{ServoFramebufferExtension.LayerLimitsAnchor}\n" +
        $"{ServoFramebufferExtension.LayerValidationAnchor}\n{ServoFramebufferExtension.LayerSizeLimitAnchor}\n" +
        $"{ServoFramebufferExtension.LayerChecksAnchor}\n{ServoFramebufferExtension.LayerCommandAnchor}\n" +
        $"{ServoFramebufferExtension.DetachAttachmentAnchor}\n{ServoFramebufferExtension.InvalidateTextureAnchor}\n" +
        $"{ServoFramebufferExtension.DetachSlotCallbackAnchor}\n{ServoFramebufferExtension.DetachObjectCallbackAnchor}\n" +
        $"{ServoFramebufferExtension.DetachObjectCallbackAnchor}\n{ServoFramebufferExtension.InvalidateRenderbufferAnchor}\n" +
        $"{ServoFramebufferExtension.Texture2DSignatureAnchor}\n{ServoFramebufferExtension.RenderbufferSignatureAnchor}\n" +
        $"{ServoFramebufferExtension.OpaqueTexture2DCallAnchor}\n{ServoFramebufferExtension.OpaqueTexture2DBodyAnchor}\n" +
        $"{ServoFramebufferExtension.Texture2DCommandAnchor}\n{ServoFramebufferExtension.RenderbufferCommandAnchor}\n" +
        $"{ServoFramebufferExtension.RenderbufferRestoreAnchor}\n{ServoFramebufferExtension.DetachBindingSignatureAnchor}\n" +
        $"{ServoFramebufferExtension.DetachBindingCallAnchor}\n{ServoFramebufferExtension.DetachBindingCallAnchor}\n" +
        $"{ServoFramebufferExtension.ReattachSignatureAnchor}\n" +
        $"if INTERESTING_ATTACHMENT_POINTS.contains(&attachment) {{\n            {ServoFramebufferExtension.ReattachCallAnchor}\n" +
        $"{ServoFramebufferExtension.ReattachCallAnchor}\n{ServoFramebufferExtension.ReattachCallAnchor}\n" +
        $"{ServoFramebufferExtension.FramebufferReflectImportAnchor}\n{ServoFramebufferExtension.FramebufferReflectCallAnchor}";

    /// <summary>Checks target and mip-aware layer validation and detachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformValidatesLayerAttachments()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, AttachmentFixture);
        await Assert.That(result).Contains("Some(constants::TEXTURE_2D_ARRAY)");
        await Assert.That(result).Contains("level as u32 > max_level");
        await Assert.That(result).Contains("context.limits().max_array_texture_layers,");
        await Assert.That(result).Contains("context.limits().max_3d_texture_size,");
        await Assert.That(result).Contains("if texture.is_invalid() {");
        await Assert.That(result).Contains(".filter(|info| (layer as u32) < info.depth())");
        await Assert.That(result).Contains("self.detach_binding(target, binding, attachment)?;");
        await Assert.That(result).Contains("self.is_initialized.set(false);");
    }

    /// <summary>Checks attachment commands and restoration use the operation target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformUsesExplicitAttachmentTargets()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, AttachmentFixture);
        await Assert.That(result).Contains("FramebufferTexture2D(\n                target,\n                attachment,");
        await Assert.That(result).Contains("FramebufferRenderbuffer(\n                target,\n                attachment,");
        await Assert.That(result).Contains("FramebufferRenderbuffer(\n                        target,\n                        attachment_point,");
        await Assert.That(result).Contains("self.set_texture2d_attachment(target, attachment, textarget, texture, level)");
        await Assert.That(result).Contains("self.set_texture2d_attachment(self.target.get().unwrap(), attachment, textarget, texture, level)");
        await Assert.That(result).Contains("self.reattach_depth_stencil(target)?;");
        await Assert.That(result).Contains("self.reattach_depth_stencil(constants::FRAMEBUFFER)?;");
        await Assert.That(result).DoesNotContain(ServoFramebufferExtension.DetachBindingCallAnchor);
    }

    /// <summary>Checks renderbuffer storage updates live attachments after publishing the new size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformRefreshesAllAttachedFramebuffersAfterRenderbufferStorage()
    {
        const string fixture = $"{ServoFramebufferExtension.FramebufferReflectImportAnchor}\n{ServoFramebufferExtension.TextureFramebufferImportAnchor}\n" +
            $"{ServoFramebufferExtension.TextureFramebufferFieldAnchor}\n{ServoFramebufferExtension.TextureFramebufferInitAnchor}\n" +
            $"{ServoFramebufferExtension.TextureFramebufferUpdatesAnchor}\n\n        {ServoFramebufferExtension.RenderbufferSizeUpdateAnchor}\n" +
            ServoFramebufferExtension.RenderbufferFramebufferMethodsAnchor;
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.RenderbufferSourcePath, fixture);
        await Assert.That(result).Contains("attached_framebuffers: DomRefCell<Vec<WeakRef<WebGLFramebuffer>>>");
        await Assert.That(result).Contains("self.size.set(Some((width, height)));\n        self.attached_framebuffers.borrow_mut().retain");
        await Assert.That(result).Contains("!fb.is_deleted() && fb.refresh_renderbuffer_attachment(self)");
        await Assert.That(result).DoesNotContain("detach_from_framebuffer");

        var framebuffer = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, AttachmentFixture);
        await Assert.That(framebuffer).Contains("self.with_matching_renderbuffers_id(&rb.id(), |_att, _name|");
        await Assert.That(framebuffer).DoesNotContain("att.detach()");
    }

    /// <summary>Checks that Servo generates weak references for framebuffers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformEnablesWeakFramebufferReferences()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.BindingConfigSourcePath, ServoFramebufferExtension.BindingConfigAnchor);
        await Assert.That(result).Contains("'WebGLFramebuffer': {\n    'weakReferenceable': True,");
        await Assert.That(result).Contains(ServoFramebufferExtension.BindingConfigAnchor);
        var framebuffer = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, AttachmentFixture);
        await Assert.That(framebuffer).Contains("use script_bindings::reflector::reflect_weak_referenceable_dom_object;");
        await Assert.That(framebuffer).Contains("reflect_weak_referenceable_dom_object(\n            cx,\n            std::rc::Rc::new(WebGLFramebuffer::new_inherited(context, id)),");
    }

    /// <summary>Checks that blit validation resolves texture and renderbuffer formats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformIncludesTextureAttachmentFormats()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, AttachmentFixture);
        await Assert.That(result).Contains("WebGLFramebufferAttachment::Texture { texture, level, image }");
        await Assert.That(result).Contains("requested_internal_format().as_gl_constant()");
        await Assert.That(result).Contains("WebGLFramebufferAttachment::Renderbuffer(rb)");
        await Assert.That(static () => ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, string.Empty))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks attachment metadata is used for cube faces, mip levels, and layer restoration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformUsesTheAttachedTextureImage()
    {
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.FramebufferSourcePath, AttachmentFixture);
        await Assert.That(result).Contains("image: TextureAttachmentImage::Target(textarget)");
        await Assert.That(result).Contains("image: TextureAttachmentImage::Layer(layer)");
        await Assert.That(result).Contains("TexImageTarget::from_gl_constant(target)?");
        await Assert.That(result).Contains("if target.is_cubic() && !texture.is_cube_complete()");
        await Assert.That(result).Contains("texture.image_info_for_target(&target, level as u32)");
        await Assert.That(result).Contains("match image.info(att_tex, *level)");
        await Assert.That(result).Contains("a_level == b_level && a_image == b_image");
        await Assert.That(result).Contains("if texture.target() == Some(constants::TEXTURE_CUBE_MAP))");
        await Assert.That(result).Contains("self.update_status();");
        await Assert.That(result).Contains("target, attachment_point, textarget, Some(texture.id()), level");
        await Assert.That(result).Contains("target, attachment_point, Some(texture.id()), level, layer");
        await Assert.That(result).DoesNotContain("att_tex.image_info_at_face(0");
        const string duplicate = AttachmentFixture + ServoFramebufferExtension.AttachmentCompletenessAnchor;
        await Assert.That(static () => ServoFramebufferExtension.Transform(
            ServoFramebufferExtension.FramebufferSourcePath,
            duplicate))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks that requested image formats are stored separately from upload formats.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformKeepsRequestedTextureFormatsSeparately()
    {
        const string fixture = $"{ServoFramebufferExtension.TextureInitAnchor}\n{ServoFramebufferExtension.TextureMipmapAnchor}\n" +
            $"{ServoFramebufferExtension.TextureStorageAnchor}\n{ServoFramebufferExtension.TextureFieldsAnchor}\n" +
            $"{ServoFramebufferExtension.TextureSetterAnchor}\n{ServoFramebufferExtension.TextureGetterAnchor}\n" +
            $"{ServoFramebufferExtension.TextureFramebufferImportAnchor}\n{ServoFramebufferExtension.TextureFramebufferFieldAnchor}\n" +
            $"{ServoFramebufferExtension.TextureFramebufferInitAnchor}\n{ServoFramebufferExtension.TextureFramebufferMethodsAnchor}\n" +
            $"{ServoFramebufferExtension.TextureFramebufferUpdatesAnchor}\n{ServoFramebufferExtension.TextureFramebufferUpdatesAnchor}\n" +
            $"{ServoFramebufferExtension.TextureMipmapDimensionsAnchor}\n{ServoFramebufferExtension.TextureStorageDepthAnchor}\n" +
            $"{ServoFramebufferExtension.TextureMipmapPowerOfTwoAnchor}\n{ServoFramebufferExtension.TextureMipmapUpdateAnchor}\n" +
            ServoFramebufferExtension.TextureMipmapLastLevelAnchor;
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.TextureSourcePath, fixture);
        await Assert.That(result).Contains("requested_internal_format: internal_format");
        await Assert.That(result).Contains("requested_internal_format: base_image_info.requested_internal_format");
        await Assert.That(result).Contains("set_requested_internal_format");
        await Assert.That(result).Contains("pub(crate) fn requested_internal_format(&self) -> TexFormat");
        await Assert.That(result).Contains("pub(crate) fn is_cube_complete(&self) -> bool");
        await Assert.That(result).Contains("pub(crate) fn depth(&self) -> u32");
        await Assert.That(result).Contains("attached_framebuffers: DomRefCell<Vec<WeakRef<WebGLFramebuffer>>>");
        await Assert.That(result).Contains("fb.refresh_texture_attachment(self)");
        await Assert.That(result).Contains("if target == TexImageTarget::Texture3D");
        await Assert.That(result).Contains("last_level = last_level.min(levels.saturating_sub(1))");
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
            $"{ServoFramebufferExtension.TextureMetadataAnchor}\n" +
            $"{ServoFramebufferExtension.Texture2DCallAnchor}\n{ServoFramebufferExtension.RenderbufferCallAnchor}\n" +
            $"{ServoFramebufferExtension.ContextRenderbufferInvalidationAnchor}\n";
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.WebGlSourcePath, fixture);
        await Assert.That(result).Contains("self.webgl_version() == WebGLVersion::WebGL2");
        await Assert.That(result).Contains("WebGL2RenderingContextConstants::DRAW_FRAMEBUFFER");
        await Assert.That(result).Contains("self.bound_read_framebuffer.get()");
        await Assert.That(result).Contains("match self.framebuffer_for_read()");
        await Assert.That(result).Contains("Some(fb) => fb.attachment_image_format(");
        await Assert.That(result).DoesNotContain(".image_info_for_target(&target, 0)");
        await Assert.That(result).Contains("fb.read_buffer()");
        await Assert.That(result).Contains("self.default_read_buffer.get() == constants::NONE");
        await Assert.That(result).Contains("texture.set_requested_internal_format(target, level, internal_format)");
        await Assert.That(result).Contains("constants::FRAMEBUFFER");
        await Assert.That(result).Contains("fb.texture2d(target, attachment, textarget, texture, level)");
        await Assert.That(result).Contains("fb.renderbuffer(target, attachment, rb)");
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
            $"{ServoFramebufferExtension.BlitOverflowAnchor}\n{ServoFramebufferExtension.AttachmentQueryDepthStencilAnchor}\n" +
            $"{ServoFramebufferExtension.LayerCallAnchor}\n" +
            $"{ServoFramebufferExtension.Texture2DCallAnchor}\n{ServoFramebufferExtension.RenderbufferCallAnchor}";
        var result = ServoFramebufferExtension.Transform(ServoFramebufferExtension.WebGl2SourcePath, fixture);
        await Assert.That(result).Contains("let fb_slot = self.base.get_read_framebuffer_slot()");
        await Assert.That(result).Contains("fb.texture_layer(target, attachment, texture, level, layer)");
        await Assert.That(result).Contains("fb.texture2d(target, attachment, textarget, texture, level)");
        await Assert.That(result).Contains("fb.renderbuffer(target, attachment, rb)");
        await Assert.That(result).Contains("let buffer = match self.base.get_draw_framebuffer_slot().get()");
        await Assert.That(result).Contains("self.default_fb_drawbuffer.get()");
        await Assert.That(result).Contains("self.base.set_default_read_buffer(src)");
        await Assert.That(result).Contains("if !fb.depth_stencil_attachments_match()");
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
