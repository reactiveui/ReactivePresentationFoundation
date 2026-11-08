using System.Reflection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

public class GlyphRunDrawingTests
{
    [Test]
    public async Task PublicSurface_DeclaredMembersAndDependencyProperties()
    {
        var type = typeof(GlyphRunDrawing);
        var members = type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Select(m => m.ToString()).Order().ToArray();
        Console.WriteLine(string.Join("\n", members));
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(Drawing));
        await Assert.That(GlyphRunDrawing.ForegroundBrushProperty.PropertyType).IsEqualTo(typeof(Brush));
        await Assert.That(GlyphRunDrawing.ForegroundBrushProperty.OwnerType).IsEqualTo(type);
        await Assert.That(GlyphRunDrawing.GlyphRunProperty.PropertyType).IsEqualTo(typeof(GlyphRun));
        await Assert.That(GlyphRunDrawing.GlyphRunProperty.OwnerType).IsEqualTo(type);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(2);
        await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNotNull();
        await Assert.That(type.GetConstructor([typeof(Brush), typeof(GlyphRun)])).IsNotNull();
        await Assert.That(type.GetProperty("ForegroundBrush")!.PropertyType).IsEqualTo(typeof(Brush));
        await Assert.That(type.GetProperty("GlyphRun")!.PropertyType).IsEqualTo(typeof(GlyphRun));
        await Assert.That(type.GetMethod("Clone", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.ReturnType).IsEqualTo(type);
        await Assert.That(type.GetMethod("CloneCurrentValue", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.ReturnType).IsEqualTo(type);
    }

    [Test]
    public async Task Runtime_LoadsGenuineWpf1013()
    {
        var location = typeof(GlyphRunDrawing).Assembly.Location;
        var version = FileVersionInfo.GetVersionInfo(location).ProductVersion;
        await Assert.That(location).Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
        await Assert.That(version).StartsWith("10.0.13-");
    }

    [Test]
    public async Task Constructors_NullAndDefaultValues()
    {
        var empty = new GlyphRunDrawing();
        var nulls = new GlyphRunDrawing(null, null);
        var emptyBrush = empty.ForegroundBrush;
        var emptyGlyph = empty.GlyphRun;
        var emptyBounds = empty.Bounds;
        var nullBrush = nulls.ForegroundBrush;
        var nullGlyph = nulls.GlyphRun;
        var nullBounds = nulls.Bounds;
        var brushOnlyBounds = new GlyphRunDrawing(Brushes.Black, null).Bounds;
        await Assert.That(emptyBrush).IsNull();
        await Assert.That(emptyGlyph).IsNull();
        await Assert.That(emptyBounds.IsEmpty).IsTrue();
        await Assert.That(nullBrush).IsNull();
        await Assert.That(nullGlyph).IsNull();
        await Assert.That(nullBounds.IsEmpty).IsTrue();
        await Assert.That(brushOnlyBounds.IsEmpty).IsTrue();
    }

    [Test]
    public async Task CloneAndFreeze_CloneBrushAndPreserveGlyphRun()
    {
        var run = CreateRun(new Point(11, 23));
        var brush = new SolidColorBrush(Colors.Coral);
        var drawing = new GlyphRunDrawing(brush, run);
        var clone = drawing.Clone();
        var current = drawing.CloneCurrentValue();
        var sameRun = ReferenceEquals(run, clone.GlyphRun) && ReferenceEquals(run, current.GlyphRun);
        var differentBrush = !ReferenceEquals(brush, clone.ForegroundBrush) && !ReferenceEquals(brush, current.ForegroundBrush);
        var canFreeze = drawing.CanFreeze;
        drawing.Freeze();
        var frozen = drawing.IsFrozen;
        var brushFrozen = brush.IsFrozen;
        var cloneUnfrozen = !clone.IsFrozen && !clone.ForegroundBrush.IsFrozen;
        await Assert.That(sameRun).IsTrue();
        await Assert.That(differentBrush).IsTrue();
        await Assert.That(canFreeze).IsTrue();
        await Assert.That(frozen).IsTrue();
        await Assert.That(brushFrozen).IsTrue();
        await Assert.That(cloneUnfrozen).IsTrue();
    }

    [Test]
    public async Task Bounds_ReflectGlyphInkAndBaselineOriginWithBrush()
    {
        var origin = new Point(11, 23);
        var run = CreateRun(origin);
        var drawing = new GlyphRunDrawing(Brushes.Black, run);
        var ink = run.ComputeInkBoundingBox();
        var bounds = drawing.Bounds;
        ink.Offset(origin.X, origin.Y);
        var shifted = new GlyphRunDrawing(Brushes.Black, CreateRun(new Point(41, 73))).Bounds;
        drawing.ForegroundBrush = null;
        var withoutBrush = drawing.Bounds;
        drawing.ForegroundBrush = Brushes.Black;
        var restored = drawing.Bounds;
        Console.WriteLine($"Bounds={bounds}; expected offset ink={ink}; shifted={shifted}");
        await Assert.That(bounds.IsEmpty).IsFalse();
        await Assert.That(bounds).IsEqualTo(ink);
        await Assert.That(shifted.X - bounds.X).IsEqualTo(30);
        await Assert.That(shifted.Y - bounds.Y).IsEqualTo(50);
        await Assert.That(shifted.Width).IsEqualTo(bounds.Width);
        await Assert.That(shifted.Height).IsEqualTo(bounds.Height);
        await Assert.That(withoutBrush.IsEmpty).IsTrue();
        await Assert.That(restored).IsEqualTo(bounds);
    }

    private static GlyphRun CreateRun(Point origin)
    {
        var font = new GlyphTypeface(new Uri(@"C:\Windows\Fonts\arial.ttf"));
        var glyph = font.CharacterToGlyphMap['A'];
        return new GlyphRun(font, 0, false, 30, 1.0f, [glyph], origin, [20.0], null, null, null, null, null, null);
    }
}
