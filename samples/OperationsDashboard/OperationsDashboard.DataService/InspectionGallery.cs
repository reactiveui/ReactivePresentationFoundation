namespace OperationsDashboard.DataService;

/// <summary>Provides deterministic, offline inspection imagery and bounded gallery navigation.</summary>
public sealed class InspectionGallery
{
    /// <summary>Gets the raster width.</summary>
    public const int Width = 480;

    /// <summary>Gets the raster height.</summary>
    public const int Height = 270;

    /// <summary>Gets the number of inspection scenes.</summary>
    public const int Count = 3;

    /// <summary>Gets the currently selected scene.</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>Gets the descriptive inspection title.</summary>
    public string Title => SelectedIndex switch
    {
        0 => "Thermal survey · pump bearing",
        1 => "Alignment grid · optical calibration",
        _ => "Signal map · network coverage",
    };

    /// <summary>Moves through the finite gallery, wrapping in either direction.</summary>
    /// <param name="offset">The relative scene displacement.</param>
    public void Move(int offset) => SelectedIndex = (int)(((long)SelectedIndex + offset) % Count + Count) % Count;

    /// <summary>Creates an independent tightly packed opaque BGRA raster for the current scene.</summary>
    /// <returns>The scene pixels in row-major order.</returns>
    public byte[] CreatePixels()
    {
        var pixels = new byte[Width * Height * 4];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var position = (y * Width + x) * 4;
                var distance = Math.Sqrt(Math.Pow(x - Width * 0.6, 2) + Math.Pow(y - Height * 0.4, 2));
                var intensity = (byte)Math.Clamp(255 - distance, 0, 255);
                var grid = x % 30 < 2 || y % 30 < 2;
                pixels[position] = SelectedIndex == 0 ? (byte)(255 - intensity) : SelectedIndex == 1 && grid ? byte.MaxValue : intensity;
                pixels[position + 1] = SelectedIndex == 1 && grid ? byte.MaxValue : (byte)(intensity / 2);
                pixels[position + 2] = SelectedIndex == 0 ? intensity : SelectedIndex == 1 && grid ? byte.MaxValue : (byte)(x * 255 / Width);
                pixels[position + 3] = byte.MaxValue;
            }
        }

        return pixels;
    }
}
