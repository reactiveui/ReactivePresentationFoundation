// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using MS.Internal;
using RPF.Presentation.Shaders;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Holds the compiled pixel shader that a shader effect runs. The shader runs in software on every platform: see docs/graphics/effects.md.</summary>
public sealed class PixelShader : Animatable
{
    /// <summary>Identifies the ShaderRenderMode dependency property.</summary>
    public static readonly DependencyProperty ShaderRenderModeProperty = DependencyProperty.Register(
        nameof(ShaderRenderMode),
        typeof(ShaderRenderMode),
        typeof(PixelShader),
        new(ShaderRenderMode.Auto));

    /// <summary>Identifies the UriSource dependency property.</summary>
    public static readonly DependencyProperty UriSourceProperty = DependencyProperty.Register(
        nameof(UriSource),
        typeof(Uri),
        typeof(PixelShader),
        new(null, OnUriSourceChanged));

    /// <summary>The message of a stream that cannot be seeked, which WPF uses for the same case.</summary>
    private const string SeekableStreamMessage = "PixelShader only accepts seekable streams.";

    /// <summary>The message of a source that is neither a file nor a pack URI, which WPF uses for the same case.</summary>
    private const string UriSchemeMessage = "Uri must be a file or pack Uri.";

    /// <summary>Stores the handlers for the invalid-shader event.</summary>
    private static EventHandler _invalidPixelShaderEncountered;

    /// <summary>Stores the compiled shader bytecode.</summary>
    private byte[] _bytecode;

    /// <summary>Stores the compiled shader, or null when the bytecode has not been compiled or is not valid.</summary>
    private PixelShaderExecutor _executor;

    /// <summary>Stores whether the current bytecode has been compiled, successfully or not.</summary>
    private bool _compiled;

    /// <summary>Stores whether property copying is running, during which a source URI is not loaded again.</summary>
    private bool _copying;

    /// <summary>Occurs when the shader bytecode cannot be used.</summary>
    public static event EventHandler InvalidPixelShaderEncountered
    {
        add => _invalidPixelShaderEncountered += value;
        remove => _invalidPixelShaderEncountered -= value;
    }

    /// <summary>Occurs when the shader bytecode was replaced, so that effects can check the registers they use against the new shader model.</summary>
    internal event EventHandler ShaderBytecodeChanged;

    /// <summary>Gets or sets whether the shader runs on the GPU or in software.</summary>
    public ShaderRenderMode ShaderRenderMode
    {
        get => (ShaderRenderMode)GetValue(ShaderRenderModeProperty);
        set => SetValue(ShaderRenderModeProperty, value);
    }

    /// <summary>Gets or sets the location of the compiled shader bytecode.</summary>
    public Uri UriSource
    {
        get => (Uri)GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    /// <summary>Gets the compiled shader bytecode that was read from a stream or a URI.</summary>
    internal byte[] Bytecode => _bytecode;

    /// <summary>Gets the major version of the shader, or zero when there is no shader.</summary>
    internal short ShaderMajorVersion { get; private set; }

    /// <summary>Gets the minor version of the shader, or zero when there is no shader.</summary>
    internal short ShaderMinorVersion { get; private set; }

    /// <summary>Creates a copy of this shader that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new PixelShader Clone() => (PixelShader)base.Clone();

    /// <summary>Creates a copy of this shader that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new PixelShader CloneCurrentValue() => (PixelShader)base.CloneCurrentValue();

    /// <summary>Reads the compiled shader bytecode from a stream, or clears the shader when the stream is null.</summary>
    /// <param name="source">The stream that contains the compiled shader.</param>
    public void SetStreamSource(Stream source)
    {
        WritePreamble();
        LoadFromStream(source);
        WritePostscript();
    }

    /// <summary>Gets the compiled shader, compiling the bytecode on first use.</summary>
    /// <returns>The shader, or null when there is no bytecode or it is not valid, which raises the invalid pixel shader event once.</returns>
    internal PixelShaderExecutor GetExecutor()
    {
        if (_compiled)
        {
            return _executor;
        }

        _compiled = true;
        if (_bytecode is not { Length: > 0 })
        {
            return null;
        }

        try
        {
            _executor = new(ShaderBytecodeReader.Parse(_bytecode));
        }
        catch (InvalidOperationException)
        {
            _executor = null;
            _invalidPixelShaderEncountered?.Invoke(this, EventArgs.Empty);
        }

        return _executor;
    }

    /// <summary>Copies the shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Copies the current shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Creates a new pixel shader for the freezable infrastructure.</summary>
    /// <returns>A new pixel shader.</returns>
    protected override Freezable CreateInstanceCore() => new PixelShader();

    /// <summary>Copies the frozen shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Copies the current frozen shader settings from another shader.</summary>
    /// <param name="sourceFreezable">The shader to copy from.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySettings((PixelShader)sourceFreezable);
    }

    /// <summary>Loads the shader from a changed source URI.</summary>
    /// <param name="d">The shader.</param>
    /// <param name="e">The change.</param>
    private static void OnUriSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var shader = (PixelShader)d;
        if (shader._copying)
        {
            return;
        }

        shader.LoadFromUri((Uri)e.NewValue);
    }

    /// <summary>Reads the bytecode named by a URI. A relative URI is resolved against the application base URI.</summary>
    /// <param name="uri">The URI, or null to clear the shader.</param>
    private void LoadFromUri(Uri uri)
    {
        if (uri is null)
        {
            LoadFromBytes(null);
            return;
        }

        if (!uri.IsAbsoluteUri)
        {
            uri = new(BaseUriHelper.BaseUri, uri);
        }

        if (!uri.IsFile && !string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(UriSchemeMessage);
        }

        LoadFromBytes(BitmapImage.ReadUriBytes(uri, XpsLoadingContext.ActivePackageUri));
    }

    /// <summary>Reads the bytecode from a stream.</summary>
    /// <param name="source">The stream, or null to clear the shader.</param>
    private void LoadFromStream(Stream source)
    {
        if (source is null)
        {
            LoadFromBytes(null);
            return;
        }

        if (!source.CanSeek)
        {
            throw new InvalidOperationException(SeekableStreamMessage);
        }

        var length = checked((int)source.Length);
        if (length % ShaderTokens.TokenSize != 0)
        {
            throw new InvalidOperationException(ShaderBytecodeReader.NotWholeTokensMessage);
        }

        var bytes = new byte[length];
        _ = source.ReadAtLeast(bytes, length, throwOnEndOfStream: false);
        LoadFromBytes(bytes);
    }

    /// <summary>Replaces the bytecode and tells the effects that use this shader.</summary>
    /// <param name="bytes">The bytecode, or null for no shader.</param>
    private void LoadFromBytes(byte[] bytes)
    {
        if (bytes is not null && bytes.Length % ShaderTokens.TokenSize != 0)
        {
            throw new InvalidOperationException(ShaderBytecodeReader.NotWholeTokensMessage);
        }

        _bytecode = bytes;
        _executor = null;
        _compiled = false;
        ShaderMajorVersion = 0;
        ShaderMinorVersion = 0;
        if (bytes is { Length: >= ShaderTokens.TokenSize })
        {
            ShaderMajorVersion = bytes[1];
            ShaderMinorVersion = bytes[0];
        }

        ShaderBytecodeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Copies the render mode, source and bytecode from another shader.</summary>
    /// <param name="source">The shader to copy from.</param>
    private void CopySettings(PixelShader source)
    {
        _copying = true;
        try
        {
            ShaderRenderMode = source.ShaderRenderMode;
            UriSource = source.UriSource;
        }
        finally
        {
            _copying = false;
        }

        LoadFromBytes(source._bytecode is null ? null : (byte[])source._bytecode.Clone());
    }
}

#nullable restore annotations
