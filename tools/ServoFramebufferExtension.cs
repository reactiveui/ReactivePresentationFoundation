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

    /// <summary>The pinned draw-framebuffer rebind following a canvas resize.</summary>
    internal const string ResizeDrawAnchor = "self.send_command(WebGLCommand::BindFramebuffer(constants::FRAMEBUFFER, id));";

    /// <summary>The shared framebuffer binding field and initial state.</summary>
    internal const string ReadBindingFieldAnchor = "bound_read_framebuffer: MutNullableDom<WebGLFramebuffer>,";

    /// <summary>The pinned initial read binding.</summary>
    internal const string ReadBindingInitAnchor = "bound_read_framebuffer: MutNullableDom::new(None),";

    /// <summary>The pinned default WebGL 2 read-buffer update.</summary>
    internal const string ReadBufferUpdateAnchor = "self.default_fb_readbuffer.set(src);";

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
    internal const string CopyFormatAnchor = "let framebuffer_format = match self.bound_draw_framebuffer.get() {\n            Some(fb) => match fb.attachment(constants::COLOR_ATTACHMENT0)";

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
        if (string.Equals(path, WebGlSourcePath, StringComparison.Ordinal))
        {
            return TransformWebGl(text);
        }

        if (string.Equals(path, WebGl2SourcePath, StringComparison.Ordinal))
        {
            return TransformWebGl2(text);
        }

        if (!string.Equals(path, SourcePath, StringComparison.Ordinal))
        {
            return text;
        }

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
        return ReplaceOnce(text, ReadBufferUpdateAnchor, """
            self.default_fb_readbuffer.set(src);
            self.base.set_default_read_buffer(src);
            """);
    }

    /// <summary>Preserves the read target when WebGL 2 resizes its drawing buffer.</summary>
    /// <param name="text">The pinned script source.</param>
    /// <returns>The modified script source.</returns>
    private static string TransformWebGl(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        text = AddReadBufferState(text);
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
                Some(fb) => match fb.attachment(if self.webgl_version() == WebGLVersion::WebGL2 {
                    fb.read_buffer()
                } else {
                    constants::COLOR_ATTACHMENT0
                })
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
