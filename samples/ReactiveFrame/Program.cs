var widthProperty = new ReactiveProperty<float>("Width", 80, static value => value >= 0 && float.IsFinite(value));
var properties = new ReactivePropertyStore();
properties.SetValue(widthProperty, 220);

var renderer = new SkiaFrameRenderer();
var frame = renderer.RenderPng(480, 240, new(24, 28, 36, 255),
    [new(32, 32, properties.GetValue(widthProperty), 80, new(75, 180, 210, 255)),
     new(100, 80, 240, 100, new(190, 90, 160, 180))]);
var destination = args.Length == 0 ? Path.GetFullPath("reactive-frame.png") : Path.GetFullPath(args[0]);
File.WriteAllBytes(destination, frame);
Console.WriteLine($"{renderer.BackendName}: {destination}");
