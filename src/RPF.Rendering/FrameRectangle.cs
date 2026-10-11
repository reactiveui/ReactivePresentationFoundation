namespace RPF.Rendering;

/// <summary>A filled axis-aligned rectangle in device pixels.</summary>
/// <param name="X">The left coordinate.</param>
/// <param name="Y">The top coordinate.</param>
/// <param name="Width">The nonnegative width.</param>
/// <param name="Height">The nonnegative height.</param>
/// <param name="Color">The fill color.</param>
public readonly record struct FrameRectangle(float X, float Y, float Width, float Height, FrameColor Color);
