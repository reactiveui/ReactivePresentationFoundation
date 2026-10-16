using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using RPF.Wpf.Skia;
using SkiaSharp;

AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    foreach (var folder in new[] { AppContext.BaseDirectory, Path.GetFullPath(args[2]) })
    {
        var path = Path.Combine(folder, name.Name + ".dll");
        if (File.Exists(path)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
    }

    return null;
};
return Run(args);

static int Run(string[] args)
{
    var fixturePath = Path.GetFullPath(args[0]);
    var output = Path.GetFullPath(args[1]);
    Directory.CreateDirectory(output);
    var fixtureHash = Hash(fixturePath);
    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(fixturePath);
    var custom = Activator.CreateInstance(assembly.GetType("RelativeSourceValidation.AncestorView", true)!)!;
    var customMarker = (int)custom.GetType().GetMethod("Check")!.Invoke(custom, null)!;
    var saved = System.Windows.Media.TextServices.Measurer;
    try
    {
        System.Windows.Media.TextServices.Measurer = new SkiaTextMeasurer();
        var window = (Window)Activator.CreateInstance(assembly.GetType("OperationsDashboard.App.RelativeSourcesWindow", true)!)!;
        var root = (StackPanel)window.Content;
        var self = window.FindName("SelfSample") as Border ?? throw new InvalidOperationException("Generated SelfSample registration missing.");
        var ancestor = window.FindName("AncestorSample") as Border ?? throw new InvalidOperationException("Generated AncestorSample registration missing.");
        var items = window.FindName("PreviousItems") as ItemsControl ?? throw new InvalidOperationException("Generated PreviousItems registration missing.");
        using var before = Render(root);
        var beforeSelf = self.RenderSize;
        var beforeAncestor = ancestor.RenderSize;
        var beforeRows = Rows(items);
        Click(root, "Resize self-bound square");
        Click(root, "Move sample between ancestor owners");
        Click(root, "Move the last item to the front");
        using var after = Render(root);
        var afterRows = Rows(items);
        var teal = SKColor.Parse("#31B89C");
        var blue = SKColor.Parse("#5D9CEC");
        var beforeTeal = Count(before, teal);
        var afterTeal = Count(after, teal);
        var beforeBlue = Count(before, blue);
        var afterBlue = Count(after, blue);
        Save(before, Path.Combine(output, "dashboard-before.png"));
        Save(after, Path.Combine(output, "dashboard-after.png"));
        var passed = customMarker == 31 && fixtureHash == Hash(fixturePath)
            && beforeSelf == new Size(48, 48) && self.RenderSize == new Size(72, 72)
            && beforeAncestor.Height == 110 && ancestor.RenderSize.Height == 170
            && string.Join(';', beforeRows) == "Alpha|;Beta|Alpha;Gamma|Beta"
            && string.Join(';', afterRows) == "Gamma|;Alpha|Gamma;Beta|Alpha"
            && afterTeal > beforeTeal && beforeTeal > 0 && afterBlue > beforeBlue && beforeBlue > 0;
        Console.WriteLine(JsonSerializer.Serialize(new { passed, customMarker, fixturePath, fixtureHash, fixtureHashAfter = Hash(fixturePath), beforeSelf, afterSelf = self.RenderSize, beforeAncestor, afterAncestor = ancestor.RenderSize, beforeRows, afterRows, beforeTeal, afterTeal, beforeBlue, afterBlue, owner = typeof(Window).Assembly.Location, ownerHash = Hash(typeof(Window).Assembly.Location), scope = "Actual RPF SDK-generated local-CLR-type page and dashboard, generated Click hooks, retained tree layout and Skia rasterization on Linux; no native WPF execution or Windows/macOS certification." }, new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }
    finally
    {
        System.Windows.Media.TextServices.Measurer = saved;
    }
}

static SKBitmap Render(UIElement root)
{
    root.Measure(new(540, 650));
    root.Arrange(new(0, 0, 540, 650));
    var bitmap = new SKBitmap(540, 650);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(SKColors.White);
    new SkiaVisualRenderer().Render(root, canvas);
    return bitmap;
}

static void Click(StackPanel root, string caption)
{
    foreach (var child in root.Children)
    {
        if (child is Button button && Equals(button.Content, caption))
        {
            button.RaiseEvent(new(Button.ClickEvent));
            return;
        }
    }

    throw new InvalidOperationException("The actual dashboard button was not found: " + caption);
}

static string[] Rows(ItemsControl owner)
{
    var values = new List<string>();
    foreach (var child in owner.VisualChildren[0].VisualChildren)
    {
        var text = new List<string>();
        Read(child, text);
        values.Add(string.Join('|', text));
    }

    return values.ToArray();
}

static void Read(System.Windows.Media.Visual visual, List<string> text)
{
    if (visual is TextBlock block) text.Add(block.Text);
    foreach (var child in visual.VisualChildren) Read(child, text);
}

static int Count(SKBitmap bitmap, SKColor color)
{
    var count = 0;
    for (var y = 0; y < bitmap.Height; y++)
    for (var x = 0; x < bitmap.Width; x++)
        if (bitmap.GetPixel(x, y) == color) count++;
    return count;
}

static void Save(SKBitmap bitmap, string path)
{
    using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
    using var stream = File.Create(path);
    data.SaveTo(stream);
}

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
