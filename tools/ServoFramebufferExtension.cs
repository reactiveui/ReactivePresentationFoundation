// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Preserves application framebuffer bindings across Servo surface changes.</summary>
internal static class ServoFramebufferExtension
{
    /// <summary>The pinned Servo WebGL thread implementation.</summary>
    internal const string SourcePath = "components/webgl/webgl_thread.rs";

    /// <summary>The pinned WebGL 2 script implementation.</summary>
    internal const string WebGl2SourcePath = "components/script/dom/webgl/webgl2renderingcontext.rs";

    /// <summary>The pinned shared WebGL script implementation.</summary>
    internal const string WebGlSourcePath = "components/script/dom/webgl/webglrenderingcontext.rs";

    /// <summary>The pinned script-side framebuffer implementation.</summary>
    internal const string FramebufferSourcePath = "components/script/dom/webgl/webglframebuffer.rs";

    /// <summary>The pinned script-side texture implementation.</summary>
    internal const string TextureSourcePath = "components/script/dom/webgl/webgltexture.rs";

    /// <summary>The pinned renderbuffer-only blit attachment format lookup.</summary>
    internal const string AttachmentFormatAnchor = "let color = match self.attachment(constants::COLOR_ATTACHMENT0) {\n" +
        "            Some(WebGLFramebufferAttachmentRoot::Renderbuffer(rb)) => Some(rb.internal_format()),\n            _ => None,\n        };\n" +
        "        let depth = match self.attachment(constants::DEPTH_ATTACHMENT) {\n" +
        "            Some(WebGLFramebufferAttachmentRoot::Renderbuffer(rb)) => Some(rb.internal_format()),\n            _ => None,\n        };\n" +
        "        let stencil = match self.attachment(constants::STENCIL_ATTACHMENT) {\n" +
        "            Some(WebGLFramebufferAttachmentRoot::Renderbuffer(rb)) => Some(rb.internal_format()),\n            _ => None,\n        };";

    /// <summary>The pinned draw-framebuffer rebind following a canvas resize.</summary>
    internal const string ResizeDrawAnchor = "self.send_command(WebGLCommand::BindFramebuffer(constants::FRAMEBUFFER, id));";

    /// <summary>The shared framebuffer binding field and initial state.</summary>
    internal const string ReadBindingFieldAnchor = "bound_read_framebuffer: MutNullableDom<WebGLFramebuffer>,";

    /// <summary>The pinned initial read binding.</summary>
    internal const string ReadBindingInitAnchor = "bound_read_framebuffer: MutNullableDom::new(None),";

    /// <summary>The pinned default WebGL 2 read-buffer update.</summary>
    internal const string ReadBufferUpdateAnchor = "self.default_fb_readbuffer.set(src);";

    /// <summary>The pinned overly broad antialiased default framebuffer blit check.</summary>
    internal const string DefaultBlitCheckAnchor = "// All attempts to blit to an antialiased back buffer should fail.\n" +
        "            if attributes.antialias {\n                return Err(InvalidOperation);\n            };\n";

    /// <summary>The pinned destination format selection for framebuffer blits.</summary>
    internal const string BlitDestinationAnchor = "let (dst_color, dst_depth, dst_stencil) = match dst_fb {";

    /// <summary>The pinned source format selection for framebuffer blits.</summary>
    internal const string BlitSourceAnchor = "let (src_color, src_depth, src_stencil) = match src_fb {";

    /// <summary>The pinned blit rectangle overflow validation.</summary>
    internal const string BlitOverflowAnchor = """
        if src_width.is_none() ||
                    dst_width.is_none() ||
                    src_height.is_none() ||
                    dst_height.is_none()
                {
                    return self.base.webgl_error(InvalidOperation);
                }
        """;

    /// <summary>The pinned read-framebuffer validation.</summary>
    internal const string ReadValidationAnchor = """
        pub(crate) fn validate_read_framebuffer(&self) -> WebGLResult<()> {
                self.validate_framebuffer()?;
                match self.bound_draw_framebuffer.get() {
                    Some(framebuffer) if !framebuffer.has_color_attachment() => Err(InvalidOperation),
                    _ => Ok(()),
                }
            }
        """;

    /// <summary>The pinned size query used by framebuffer reads.</summary>
    internal const string ReadSizeAnchor = "pub(crate) fn get_current_framebuffer_size(&self) -> Option<(i32, i32)> {\n        match self.bound_draw_framebuffer.get()";

    /// <summary>The pinned source format selection for framebuffer-to-texture copies.</summary>
    internal const string CopyFormatAnchor = """
        let framebuffer_format = match self.bound_draw_framebuffer.get() {
                    Some(fb) => match fb.attachment(constants::COLOR_ATTACHMENT0) {
                        Some(WebGLFramebufferAttachmentRoot::Renderbuffer(rb)) => {
                            TexFormat::from_gl_constant(rb.internal_format())
                        },
                        Some(WebGLFramebufferAttachmentRoot::Texture(texture)) => texture
                            .image_info_for_target(&target, 0)
                            .map(|info| info.internal_format()),
                        None => None,
                    },
        """;

    /// <summary>The pinned texture import in the framebuffer module.</summary>
    internal const string AttachmentTextureImportAnchor = "use crate::dom::webgl::webgltexture::WebGLTexture;";

    /// <summary>The pinned texture attachment metadata.</summary>
    internal const string AttachmentTextureFieldAnchor = "texture: Dom<WebGLTexture>,\n        level: i32,";

    /// <summary>The pinned attachment methods.</summary>
    internal const string AttachmentMethodsAnchor = "impl WebGLFramebufferAttachment {";

    /// <summary>The pinned texture completeness lookup.</summary>
    internal const string AttachmentCompletenessAnchor = """
        Some(WebGLFramebufferAttachment::Texture {
                        texture: att_tex,
                        level,
                    }) => match att_tex.image_info_at_face(0, *level as u32) {
        """;

    /// <summary>The pinned source of attachment information for object queries.</summary>
    internal const string AttachmentRootAnchor = "pub(crate) fn attachment(&self, attachment: u32) -> Option<WebGLFramebufferAttachmentRoot> {";

    /// <summary>The pinned return of cached status for nonopaque framebuffers.</summary>
    internal const string AttachmentStatusAnchor = "self.status.get()\n        // TODO: if a framebuffer has an attachment which is invalid due to";

    /// <summary>The pinned texture attachment restoration.</summary>
    internal const string AttachmentRestoreAnchor = """
        WebGLFramebufferAttachment::Texture { ref texture, level } => {
                            texture.attach_to_framebuffer(self);
                            webgl_object.send_command(WebGLCommand::FramebufferTexture2D(
                                self.target.get().unwrap(),
                                attachment_point,
                                texture.target().expect("missing texture target"),
                                Some(texture.id()),
                                level,
                            ));
                        },
        """;

    /// <summary>The pinned attachment assignment shared by 2D and layer attachment methods.</summary>
    internal const string AttachmentAssignmentAnchor = "texture: Dom::from_ref(texture),\n                    level,";

    /// <summary>The end of the pinned texture assignment branches.</summary>
    internal const string AttachmentAssignmentEnd = """

                        });
                        self.mirror_alias(binding, attachment);
                        texture.attach_to_framebuffer(self);

                        Some(texture.id())
                    },
        """;

    /// <summary>The pinned completeness check for matching depth and stencil attachments.</summary>
    internal const string AttachmentDepthStencilAnchor = """
        use WebGLFramebufferAttachment::{Renderbuffer, Texture};
                        match (&*z, &*s) {
                            (Some(Renderbuffer(a)), Some(Renderbuffer(b))) => a.id() == b.id(),
                            (Some(Texture { texture: a, .. }), Some(Texture { texture: b, .. })) => {
                                a.id() == b.id()
                            },
                            _ => !has_z || !has_s,
                        }
        """;

    /// <summary>The pinned attachment query check for matching depth and stencil attachments.</summary>
    internal const string AttachmentQueryDepthStencilAnchor = """
        let a = fb.attachment(constants::DEPTH_ATTACHMENT);
                        let b = fb.attachment(constants::STENCIL_ATTACHMENT);
                        match (a, b) {
                            (Some(Renderbuffer(ref a)), Some(Renderbuffer(ref b))) if a.id() == b.id() => {
                            },
                            (Some(Texture(ref a)), Some(Texture(ref b))) if a.id() == b.id() => {},
                            (None, None) => {},
                            _ => return Err(InvalidOperation),
                        }
        """;

    /// <summary>The pinned effective texture format computation following initialization.</summary>
    internal const string TextureMetadataAnchor = "let internal_format = self\n            .extension_manager\n" +
        "            .get_effective_tex_internal_format(internal_format, data_type.as_gl_constant());";

    /// <summary>The pinned initial image metadata.</summary>
    internal const string TextureInitAnchor = "let image_info = ImageInfo {\n            width,\n            height,\n            depth,\n            internal_format,\n            data_type,";

    /// <summary>The pinned generated mipmap image metadata.</summary>
    internal const string TextureMipmapAnchor = "internal_format: base_image_info.internal_format,\n                data_type: base_image_info.data_type,";

    /// <summary>The pinned immutable-storage image metadata.</summary>
    internal const string TextureStorageAnchor = "depth,\n                internal_format,\n                data_type: None,";

    /// <summary>The pinned image metadata fields.</summary>
    internal const string TextureFieldsAnchor = "internal_format: TexFormat,\n    #[no_trace]\n    data_type: Option<TexDataType>,";

    /// <summary>The pinned image metadata setter insertion point.</summary>
    internal const string TextureSetterAnchor = "fn set_image_infos_at_level(&self, level: u32, image_info: ImageInfo) {";

    /// <summary>The pinned image metadata accessor insertion point.</summary>
    internal const string TextureGetterAnchor = "pub(crate) fn data_type(&self) -> Option<TexDataType> {";

    /// <summary>The pinned texture cube completeness check.</summary>
    internal const string TextureCubeCompletenessAnchor = "fn is_cube_complete(&self) -> bool {";

    /// <summary>The pinned read-pixels validation target.</summary>
    internal const string ReadPixelsAnchor = "let fb_slot = self.base.get_draw_framebuffer_slot();\n        let fb_readbuffer_valid";

    /// <summary>The pinned draw-buffer query target.</summary>
    internal const string DrawQueryAnchor = "constants::DRAW_BUFFER0..=constants::DRAW_BUFFER15 => {\n                let buffer = match self.base.get_read_framebuffer_slot().get() {";

    /// <summary>The pinned default draw-buffer query value.</summary>
    internal const string DefaultDrawQueryAnchor = "None if parameter == constants::DRAW_BUFFER0 => {\n                        self.default_fb_readbuffer.get()";

    /// <summary>The missing swap-chain branch in the pinned resize implementation.</summary>
    internal const string MissingChainAnchor = """
                } else {
                    error!("Failed to find swap chain");
                }
        """;

    /// <summary>The pinned rebinding data declaration.</summary>
    internal const string FieldsAnchor = """
        struct FramebufferRebindingInfo {
            flags: FramebufferRebindingFlags,
            viewport: [GLint; 4],
        }
        """;

    /// <summary>The pinned constructor for saved rebinding state.</summary>
    internal const string ConstructorAnchor = "FramebufferRebindingInfo { flags, viewport }";

    /// <summary>The pinned early exit that skips restoring user framebuffers.</summary>
    internal const string EarlyReturnAnchor = """
                if self.flags.is_empty() {
                    return;
                }

        """;

    /// <summary>The pinned read target restoration.</summary>
    internal const string ReadAnchor = """
                    unsafe { gl.bind_framebuffer(gl::READ_FRAMEBUFFER, context_surface_framebuffer) };
                }
        """;

    /// <summary>The pinned draw target restoration.</summary>
    internal const string DrawAnchor = """
                    unsafe { gl.bind_framebuffer(gl::DRAW_FRAMEBUFFER, context_surface_framebuffer) };
                }
        """;

    /// <summary>Applies guarded changes to Servo's shared resize and presentation rebinding helper.</summary>
    /// <param name="relativePath">The external source path.</param>
    /// <param name="text">The external source content.</param>
    /// <returns>The modified source, or unchanged unrelated content.</returns>
    internal static string Transform(string relativePath, string text)
    {
        var path = relativePath.Replace('\\', '/');
        if (string.Equals(path, TextureSourcePath, StringComparison.Ordinal))
        {
            return TransformTextureMetadata(text);
        }

        if (string.Equals(path, FramebufferSourcePath, StringComparison.Ordinal))
        {
            return TransformAttachmentFormats(text);
        }

        if (string.Equals(path, WebGlSourcePath, StringComparison.Ordinal))
        {
            return TransformWebGl(text);
        }

        if (string.Equals(path, WebGl2SourcePath, StringComparison.Ordinal))
        {
            return TransformWebGl2(text);
        }

        return string.Equals(path, SourcePath, StringComparison.Ordinal) ? TransformWebGlThread(text) : text;
    }

    /// <summary>Restores framebuffer bindings across Surfman surface changes.</summary>
    /// <param name="text">The pinned WebGL thread source.</param>
    /// <returns>The modified source.</returns>
    private static string TransformWebGlThread(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        text = ReplaceOnce(text, MissingChainAnchor, """
                    } else {
                        return Err(format!("Failed to find swap chain for {:?}", context_id));
                    }
            """);
        text = ReplaceOnce(text, FieldsAnchor, """
            struct FramebufferRebindingInfo {
                flags: FramebufferRebindingFlags,
                viewport: [GLint; 4],
                read_framebuffer: Option<gl::NativeFramebuffer>,
                draw_framebuffer: Option<gl::NativeFramebuffer>,
                read_buffer: u32,
                draw_buffer: u32,
            }
            """);
        text = ReplaceOnce(text, ConstructorAnchor, """
            FramebufferRebindingInfo {
                flags, viewport, read_framebuffer, draw_framebuffer,
                read_buffer: gl.get_parameter_i32(gl::READ_BUFFER) as u32,
                draw_buffer: gl.get_parameter_i32(gl::DRAW_BUFFER0) as u32,
            }
            """);
        text = ReplaceOnce(text, EarlyReturnAnchor, string.Empty);
        text = ReplaceOnce(text, ReadAnchor, """
                    unsafe {
                        gl.bind_framebuffer(gl::READ_FRAMEBUFFER, context_surface_framebuffer);
                        gl.read_buffer(self.read_buffer);
                    }
                } else {
                    unsafe { gl.bind_framebuffer(gl::READ_FRAMEBUFFER, self.read_framebuffer) };
                }
            """);
        return ReplaceOnce(text, DrawAnchor, """
                    unsafe {
                        gl.bind_framebuffer(gl::DRAW_FRAMEBUFFER, context_surface_framebuffer);
                        gl.draw_buffers(&[self.draw_buffer]);
                    }
                } else {
                    unsafe { gl.bind_framebuffer(gl::DRAW_FRAMEBUFFER, self.draw_framebuffer) };
                }
            """);
    }

    /// <summary>Uses the appropriate read and draw targets for WebGL 2 queries and reads.</summary>
    /// <param name="text">The pinned WebGL 2 source.</param>
    /// <returns>The modified source.</returns>
    private static string TransformWebGl2(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        text = ReplaceOnce(text, ReadPixelsAnchor, ReadPixelsAnchor.Replace("get_draw_framebuffer_slot", "get_read_framebuffer_slot", StringComparison.Ordinal));
        text = ReplaceOnce(text, DrawQueryAnchor, DrawQueryAnchor.Replace("get_read_framebuffer_slot", "get_draw_framebuffer_slot", StringComparison.Ordinal));
        text = ReplaceOnce(text, DefaultDrawQueryAnchor, DefaultDrawQueryAnchor.Replace("default_fb_readbuffer", "default_fb_drawbuffer", StringComparison.Ordinal));
        text = ReplaceOnce(text, AttachmentQueryDepthStencilAnchor, """
            if !fb.depth_stencil_attachments_match() {
                                return Err(InvalidOperation);
                            }
            """);
        text = ReplaceOnce(text, ReadBufferUpdateAnchor, """
            self.default_fb_readbuffer.set(src);
            self.base.set_default_read_buffer(src);
            """);
        text = ReplaceOnce(text, DefaultBlitCheckAnchor, string.Empty);
        text = ReplaceOnce(text, BlitOverflowAnchor, BlitOverflowAnchor.Replace("InvalidOperation", "InvalidValue", StringComparison.Ordinal));
        text = ReplaceOnce(text, BlitSourceAnchor, """
            if src_fb.is_none() && attributes.antialias &&
                (src_x0 != dst_x0 || src_y0 != dst_y0 || src_x1 != dst_x1 || src_y1 != dst_y1) {
                return self.base.webgl_error(InvalidOperation);
            }
            let (src_color, src_depth, src_stencil) = match src_fb {
            """);
        return ReplaceOnce(text, BlitDestinationAnchor, """
            if dst_fb.is_none() && attributes.antialias {
                return self.base.webgl_error(InvalidOperation);
            }
            let (dst_color, dst_depth, dst_stencil) = match dst_fb {
            """);
    }

    /// <summary>Preserves the read target when WebGL 2 resizes its drawing buffer.</summary>
    /// <param name="text">The pinned script source.</param>
    /// <returns>The modified script source.</returns>
    private static string TransformWebGl(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        text = AddReadBufferState(text);
        text = PreserveTextureInternalFormat(text);
        text = ReplaceOnce(text, ReadValidationAnchor, """
            fn framebuffer_for_read(&self) -> Option<DomRoot<WebGLFramebuffer>> {
                if self.webgl_version() == WebGLVersion::WebGL2 {
                    self.bound_read_framebuffer.get()
                } else {
                    self.bound_draw_framebuffer.get()
                }
            }

            pub(crate) fn set_default_read_buffer(&self, buffer: u32) {
                self.default_read_buffer.set(buffer);
            }

            pub(crate) fn validate_read_framebuffer(&self) -> WebGLResult<()> {
                match self.framebuffer_for_read() {
                    Some(framebuffer) => {
                        if matches!(framebuffer.check_status_for_rendering(), CompleteForRendering::Incomplete) {
                            return Err(InvalidFramebufferOperation);
                        }
                        let has_color = if self.webgl_version() == WebGLVersion::WebGL2 {
                            framebuffer.attachment(framebuffer.read_buffer()).is_some()
                        } else {
                            framebuffer.has_color_attachment()
                        };
                        if !has_color {
                            return Err(InvalidOperation);
                        }
                        Ok(())
                    },
                    None if self.webgl_version() == WebGLVersion::WebGL2 &&
                        self.default_read_buffer.get() == constants::NONE => Err(InvalidOperation),
                    None => Ok(()),
                }
            }
            """);
        text = ReplaceOnce(text, ReadSizeAnchor, ReadSizeAnchor.Replace("self.bound_draw_framebuffer.get()", "self.framebuffer_for_read()", StringComparison.Ordinal));
        text = ReplaceOnce(text, CopyFormatAnchor, """
            let framebuffer_format = match self.framebuffer_for_read() {
                        Some(fb) => fb.attachment_image_format(if self.webgl_version() == WebGLVersion::WebGL2 {
                            fb.read_buffer()
                        } else {
                            constants::COLOR_ATTACHMENT0
                        }),
            """);
        return ReplaceOnce(text, ResizeDrawAnchor, """
        let target = if self.webgl_version() == WebGLVersion::WebGL2 {
            WebGL2RenderingContextConstants::DRAW_FRAMEBUFFER
        } else {
            constants::FRAMEBUFFER
        };
        self.send_command(WebGLCommand::BindFramebuffer(target, id));
        """);
    }

    /// <summary>Records the requested texture format without changing the existing upload metadata.</summary>
    /// <param name="text">The pinned script source.</param>
    /// <returns>The modified source.</returns>
    private static string PreserveTextureInternalFormat(string text)
    {
        return ReplaceOnce(text, TextureMetadataAnchor, """
            texture.set_requested_internal_format(target, level, internal_format);
            let internal_format = self
                .extension_manager
                .get_effective_tex_internal_format(internal_format, data_type.as_gl_constant());
            """);
    }

    /// <summary>Resolves framebuffer metadata from the attached texture image.</summary>
    /// <param name="text">The pinned framebuffer source.</param>
    /// <returns>The modified source.</returns>
    private static string TransformAttachmentFormats(string text)
    {
        text = TrackAttachedImages(text.Replace("\r\n", "\n", StringComparison.Ordinal));
        text = RestoreAttachedImages(text);
        text = ReplaceOnce(text, AttachmentStatusAnchor, $$"""
            // Texture redefinition only updates one framebuffer's cached status.
                    // Check cube attachments again here so shared cube maps stay current.
                    if self.colors.iter().chain([&self.depth, &self.stencil, &self.depthstencil]).any(|binding| {
                        matches!(&*binding.borrow(), Some(WebGLFramebufferAttachment::Texture { texture, .. })
                            if texture.target() == Some(constants::TEXTURE_CUBE_MAP))
                    }) {
                        self.update_status();
                    }

                    {{AttachmentStatusAnchor}}
            """);
        return ReplaceOnce(text, AttachmentFormatAnchor, """
            let attachment_format = |attachment| {
                self.attachment_binding(attachment).and_then(|binding| {
                    match &*binding.borrow() {
                        Some(WebGLFramebufferAttachment::Renderbuffer(rb)) => Some(rb.internal_format()),
                        Some(WebGLFramebufferAttachment::Texture { texture, level, image }) => image
                            .info(texture, *level)
                            .map(|info| info.requested_internal_format().as_gl_constant()),
                        None => None,
                    }
                })
            };
            let color = attachment_format(constants::COLOR_ATTACHMENT0);
            let depth = attachment_format(constants::DEPTH_ATTACHMENT);
            let stencil = attachment_format(constants::STENCIL_ATTACHMENT);
            """);
    }

    /// <summary>Records and resolves the exact image used for a texture attachment.</summary>
    /// <param name="text">The pinned framebuffer source.</param>
    /// <returns>The modified source.</returns>
    private static string TrackAttachedImages(string text)
    {
        text = ReplaceOnce(text, AttachmentTextureImportAnchor, """
            use servo_canvas_traits::webgl::TexFormat;
            use crate::dom::webgl::validations::types::TexImageTarget;
            use crate::dom::webgl::webgltexture::{ImageInfo, WebGLTexture};
            """);
        text = ReplaceOnce(text, AttachmentTextureFieldAnchor, $"{AttachmentTextureFieldAnchor}\n        #[no_trace]\n        image: TextureAttachmentImage,");
        text = ReplaceOnce(text, AttachmentMethodsAnchor, """
            #[derive(Clone, Copy, PartialEq, MallocSizeOf)]
            enum TextureAttachmentImage {
                Target(u32),
                Layer(i32),
            }

            impl TextureAttachmentImage {
                fn info(self, texture: &WebGLTexture, level: i32) -> Option<ImageInfo> {
                    match self {
                        Self::Target(target) => {
                            let target = TexImageTarget::from_gl_constant(target)?;
                            if target.is_cubic() && !texture.is_cube_complete() {
                                return None;
                            }
                            texture.image_info_for_target(&target, level as u32)
                        },
                        Self::Layer(_) => texture.image_info_at_face(0, level as u32),
                    }
                }
            }

            impl WebGLFramebufferAttachment {
            """);
        text = ReplaceOnce(text, AttachmentCompletenessAnchor, """
            Some(WebGLFramebufferAttachment::Texture {
                            texture: att_tex,
                            level,
                            image,
                        }) => match image.info(att_tex, *level) {
            """);
        const string assignment = AttachmentAssignmentAnchor + AttachmentAssignmentEnd;
        const string targetAssignment = $"{assignment}\n\n            _ => None,";
        const string layerAssignment = $"{assignment}\n            _ => None,";
        const string targetImage = $"{AttachmentAssignmentAnchor}\n                    image: TextureAttachmentImage::Target(textarget),";
        const string layerImage = $"{AttachmentAssignmentAnchor}\n                    image: TextureAttachmentImage::Layer(layer),";
        text = ReplaceOnce(text, targetAssignment, targetAssignment.Replace(AttachmentAssignmentAnchor, targetImage, StringComparison.Ordinal));
        return ReplaceOnce(text, layerAssignment, layerAssignment.Replace(AttachmentAssignmentAnchor, layerImage, StringComparison.Ordinal));
    }

    /// <summary>Preserves the selected image when restoring or querying attachments.</summary>
    /// <param name="text">The pinned framebuffer source.</param>
    /// <returns>The modified source.</returns>
    private static string RestoreAttachedImages(string text)
    {
        text = ReplaceOnce(text, AttachmentDepthStencilAnchor, "!has_z || !has_s || self.depth_stencil_attachments_match()");
        text = ReplaceOnce(text, AttachmentRestoreAnchor, """
            WebGLFramebufferAttachment::Texture { ref texture, level, image } => {
                                texture.attach_to_framebuffer(self);
                                let target = self.target.get().unwrap();
                                let command = match image {
                                    TextureAttachmentImage::Target(textarget) => WebGLCommand::FramebufferTexture2D(
                                        target, attachment_point, textarget, Some(texture.id()), level,
                                    ),
                                    TextureAttachmentImage::Layer(layer) => WebGLCommand::FramebufferTextureLayer(
                                        target, attachment_point, Some(texture.id()), level, layer,
                                    ),
                                };
                                webgl_object.send_command(command);
                            },
            """);
        return ReplaceOnce(text, AttachmentRootAnchor, """
            pub(crate) fn depth_stencil_attachments_match(&self) -> bool {
                    use WebGLFramebufferAttachment::{Renderbuffer, Texture};
                    match (&*self.depth.borrow(), &*self.stencil.borrow()) {
                        (Some(Renderbuffer(a)), Some(Renderbuffer(b))) => a.id() == b.id(),
                        (Some(Texture { texture: a, level: a_level, image: a_image }),
                         Some(Texture { texture: b, level: b_level, image: b_image })) => {
                            a.id() == b.id() && a_level == b_level && a_image == b_image
                        },
                        (None, None) => true,
                        _ => false,
                    }
                }

                pub(crate) fn attachment_image_format(&self, attachment: u32) -> Option<TexFormat> {
                    let binding = self.attachment_binding(attachment)?;
                    let attachment = binding.borrow();
                    match &*attachment {
                        Some(WebGLFramebufferAttachment::Renderbuffer(rb)) => TexFormat::from_gl_constant(rb.internal_format()),
                        Some(WebGLFramebufferAttachment::Texture { texture, level, image }) => image
                            .info(texture, *level)
                            .map(|info| info.internal_format()),
                        None => None,
                    }
                }

                pub(crate) fn attachment(&self, attachment: u32) -> Option<WebGLFramebufferAttachmentRoot> {
            """);
    }

    /// <summary>Preserves requested image formats through initialization, mipmaps and storage.</summary>
    /// <param name="text">The pinned texture source.</param>
    /// <returns>The modified source.</returns>
    private static string TransformTextureMetadata(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        text = ReplaceOnce(text, TextureCubeCompletenessAnchor, $"pub(crate) {TextureCubeCompletenessAnchor}");
        text = ReplaceOnce(text, TextureInitAnchor, TextureInitAnchor.Replace(
            "            data_type,",
            "            requested_internal_format: internal_format,\n            data_type,",
            StringComparison.Ordinal));
        text = ReplaceOnce(text, TextureMipmapAnchor, TextureMipmapAnchor.Replace(
            "                data_type:",
            "                requested_internal_format: base_image_info.requested_internal_format,\n                data_type:",
            StringComparison.Ordinal));
        text = ReplaceOnce(text, TextureStorageAnchor, TextureStorageAnchor.Replace(
            "                data_type:",
            "                requested_internal_format: internal_format,\n                data_type:",
            StringComparison.Ordinal));
        text = ReplaceOnce(text, TextureFieldsAnchor, """
            internal_format: TexFormat,
            #[no_trace]
            requested_internal_format: TexFormat,
            #[no_trace]
            data_type: Option<TexDataType>,
            """);
        text = ReplaceOnce(text, TextureSetterAnchor, """
            pub(crate) fn set_requested_internal_format(&self, target: TexImageTarget, level: u32, format: TexFormat) {
                let face = self.face_index_for_target(&target);
                let mut info = self.image_info_at_face(face, level).expect("initialized texture image");
                info.requested_internal_format = format;
                self.set_image_infos_at_level_and_face(level, face, info);
            }

            fn set_image_infos_at_level(&self, level: u32, image_info: ImageInfo) {
            """);
        return ReplaceOnce(text, TextureGetterAnchor, """
            pub(crate) fn requested_internal_format(&self) -> TexFormat {
                self.requested_internal_format
            }

            pub(crate) fn data_type(&self) -> Option<TexDataType> {
            """);
    }

    /// <summary>Tracks the WebGL 2 default read-buffer selection in the shared context.</summary>
    /// <param name="text">The pinned script source.</param>
    /// <returns>The modified source.</returns>
    private static string AddReadBufferState(string text)
    {
        text = ReplaceOnce(text, ReadBindingFieldAnchor, """
            bound_read_framebuffer: MutNullableDom<WebGLFramebuffer>,
            default_read_buffer: Cell<u32>,
            """);
        return ReplaceOnce(text, ReadBindingInitAnchor, """
            bound_read_framebuffer: MutNullableDom::new(None),
            default_read_buffer: Cell::new(constants::BACK),
            """);
    }

    /// <summary>Replaces exactly one source anchor.</summary>
    /// <param name="text">The source content.</param>
    /// <param name="anchor">The required source fragment.</param>
    /// <param name="replacement">The replacement fragment.</param>
    /// <returns>The modified source.</returns>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo framebuffer source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
