namespace RPF.Rendering;

/// <summary>Renders portable rectangle frames without a desktop window.</summary>
public interface IFrameRenderer
{
    /// <summary>Gets the backend's diagnostic name.</summary>
    string BackendName { get; }

    /// <summary>Renders a frame into PNG data. Later rectangles paint over earlier ones.</summary>
    byte[] RenderPng(int width, int height, FrameColor background, ReadOnlySpan<FrameRectangle> rectangles);
}
