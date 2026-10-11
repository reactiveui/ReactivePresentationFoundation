namespace RPF.Rendering;

/// <summary>An unpremultiplied sRGB color with byte-sized channels.</summary>
/// <param name="Red">The red channel.</param>
/// <param name="Green">The green channel.</param>
/// <param name="Blue">The blue channel.</param>
/// <param name="Alpha">The alpha channel.</param>
public readonly record struct FrameColor(byte Red, byte Green, byte Blue, byte Alpha);
