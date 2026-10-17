using PropertyMetadata = System.Windows.PropertyMetadata;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

[NotInParallel]
public sealed class FocusCoverageGaps
{
    [Test]
    public async Task PublishedValidationCallbacksRejectWrongTypesAndOutOfRangeEnums()
    {
        var properties = new[] { UIElement.VisibilityProperty, Control.HorizontalContentAlignmentProperty, Control.VerticalContentAlignmentProperty, TextBox.CharacterCasingProperty, Border.BorderThicknessProperty, Border.PaddingProperty };
        foreach (var property in properties)
        {
            var callback = property.ValidateValueCallback;
            await Assert.That(callback(new object())).IsFalse();
            await Assert.That(callback(null!)).IsFalse();
        }

        await Assert.That(UIElement.VisibilityProperty.ValidateValueCallback((Visibility)99)).IsFalse();
        await Assert.That(Control.HorizontalContentAlignmentProperty.ValidateValueCallback((HorizontalAlignment)99)).IsFalse();
        await Assert.That(Control.VerticalContentAlignmentProperty.ValidateValueCallback((VerticalAlignment)99)).IsFalse();
        await Assert.That(TextBox.CharacterCasingProperty.ValidateValueCallback((CharacterCasing)99)).IsFalse();
        foreach (var value in Enum.GetValues<Visibility>())
            await Assert.That(UIElement.VisibilityProperty.ValidateValueCallback(value)).IsTrue();
        foreach (var value in Enum.GetValues<HorizontalAlignment>())
            await Assert.That(Control.HorizontalContentAlignmentProperty.ValidateValueCallback(value)).IsTrue();
        foreach (var value in Enum.GetValues<VerticalAlignment>())
            await Assert.That(Control.VerticalContentAlignmentProperty.ValidateValueCallback(value)).IsTrue();
        foreach (var value in Enum.GetValues<CharacterCasing>())
            await Assert.That(TextBox.CharacterCasingProperty.ValidateValueCallback(value)).IsTrue();
    }

    [Test]
    public async Task OpacityInvalidatesDrawingAndClippingInvalidatesArrange()
    {
        var element = new UIElement();
        element.Measure(new(50, 50));
        element.Arrange(new(0, 0, 50, 50));
        var invalidations = 0;
        element.Invalidated += (_, _) => invalidations++;
        element.Opacity = 0.5;
        var opacityInvalidations = invalidations;
        element.ClipToBounds = true;
        var arrangeValid = element.IsArrangeValid;
        await Assert.That(opacityInvalidations).IsGreaterThan(0);
        await Assert.That(arrangeValid).IsFalse();
    }

    [Test]
    public async Task FocusedMultilineTextDrawsOnlyTheCaretOnItsOwnLine()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new FixedMeasurer();
        RectangleDrawCommand[] rectangles;
        var background = new SolidColorBrush(Colors.Red);
        var foreground = new SolidColorBrush(Colors.Black);
        var box = new TextBox { Text = "ab\ncd\nef", FontSize = 10, Background = background, Foreground = foreground, BorderBrush = null, Padding = new(0), BorderThickness = new(0) };
        bool focused;
        try
        {
            box.Measure(new(100, 100));
            box.Arrange(new(0, 0, 100, 100));
            box.CaretIndex = 4;
            focused = box.Focus();
            using var drawing = new DrawingContext();
            box.RenderDrawing(drawing);
            rectangles = drawing.Commands.OfType<RectangleDrawCommand>().ToArray();
        }
        finally
        {
            _ = Keyboard.Focus(null);
            TextServices.Measurer = previous;
        }

        await Assert.That(focused).IsTrue();
        await Assert.That(rectangles.Length).IsEqualTo(2);
        await Assert.That(rectangles[0].Brush).IsSameReferenceAs(background);
        await Assert.That(rectangles[1].Brush).IsSameReferenceAs(foreground);
        await Assert.That(rectangles[1].Rect).IsEqualTo(new Rect(10, 14, 1, 14));
    }

    [Test]
    public async Task PointerPastLineEndSelectsAfterLastWholeGrapheme()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new FixedMeasurer();
        var box = new TextBox { Text = "first\na😀", FontSize = 10, BorderThickness = new(0), Padding = new(0) };
        int caret;
        try
        {
            box.DispatchPointerPressed(new(1000, 20));
            caret = box.CaretIndex;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            TextServices.Measurer = previous;
        }

        await Assert.That(caret).IsEqualTo("first\na😀".Length);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AttachmentCommitsFocusCleanupAndPreservesFirstCallbackFailure(bool failMeasure)
    {
        var parent = new Probe { IsEnabled = false };
        var child = new Probe { Focusable = true };
        var measureFailure = new InvalidOperationException("measure");
        var focusFailure = new InvalidOperationException("focus");
        EventHandler invalidated = (_, _) => { if (failMeasure) throw measureFailure; };
        RoutedEventHandler lost = (_, _) => throw focusFailure;
        Exception? observed;
        bool cleared;
        bool attached;
        try
        {
            _ = child.Focus();
            child.Invalidated += invalidated;
            child.AddHandler(UIElement.LostKeyboardFocusEvent, lost);
            observed = Capture(() => parent.Attach(child));
            cleared = Keyboard.FocusedElement is null && !child.IsKeyboardFocused;
            attached = ReferenceEquals(child.VisualParent, parent);
        }
        finally
        {
            child.Invalidated -= invalidated;
            child.RemoveHandler(UIElement.LostKeyboardFocusEvent, lost);
            _ = Keyboard.Focus(null);
        }

        await Assert.That(observed).IsSameReferenceAs(failMeasure ? measureFailure : focusFailure);
        await Assert.That(cleared).IsTrue();
        await Assert.That(attached).IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachmentPreservesFirstFailureAcrossPointerAndFocusCleanup(bool failPointer)
    {
        var parent = new Probe();
        var child = new Probe { Focusable = true };
        parent.Attach(child);
        var pointerFailure = new InvalidOperationException("pointer");
        var focusFailure = new InvalidOperationException("focus");
        RoutedEventHandler lost = (_, _) => throw focusFailure;
        Exception? observed;
        bool cleared;
        try
        {
            _ = child.Focus();
            child.Cancellation = () => { if (failPointer) throw pointerFailure; };
            child.AddHandler(UIElement.LostKeyboardFocusEvent, lost);
            observed = Capture(() => parent.Detach(child));
            cleared = Keyboard.FocusedElement is null && !child.IsKeyboardFocused && child.VisualParent is null;
        }
        finally
        {
            child.Cancellation = null;
            child.RemoveHandler(UIElement.LostKeyboardFocusEvent, lost);
            _ = Keyboard.Focus(null);
        }

        await Assert.That(observed).IsSameReferenceAs(failPointer ? pointerFailure : focusFailure);
        await Assert.That(cleared).IsTrue();
    }

    [Test]
    public async Task ReentrantAncestorPropertyReadPreservesNewerFocus()
    {
        var parent = new Probe { Focusable = true };
        var child = new Probe { Focusable = true };
        var replacement = new UIElement { Focusable = true };
        parent.Attach(child);
        bool retained;
        try
        {
            _ = child.Focus();
            child.Focusable = false;
            parent.FocusableRead = () => replacement.Focus();
            child.Dispatcher.Pump();
            retained = ReferenceEquals(Keyboard.FocusedElement, replacement) && replacement.IsKeyboardFocused && !child.IsKeyboardFocused;
        }
        finally
        {
            parent.FocusableRead = null;
            _ = Keyboard.Focus(null);
            child.Dispatcher.Pump();
        }

        await Assert.That(retained).IsTrue();
    }

    [Test]
    public async Task AddOwnerRejectsMetadataPreviouslyOverriddenForThatType()
    {
        var property = DependencyProperty.Register(nameof(AddOwnerRejectsMetadataPreviouslyOverriddenForThatType), typeof(int), typeof(Original), new PropertyMetadata(1));
        property.OverrideMetadata(typeof(OriginalDerived), new PropertyMetadata(2));
        var observed = Capture(() => property.AddOwner(typeof(OriginalDerived), new PropertyMetadata(3)));
        var retained = property.GetMetadata(typeof(OriginalDerived)).DefaultValue;
        await Assert.That(observed).IsTypeOf<ArgumentException>();
        await Assert.That(retained).IsEqualTo(2);
    }

    [Test]
    public async Task AddedOwnerDescendantInheritsItsRegisteredOwnersCallback()
    {
        var callbacks = new List<string>();
        var property = DependencyProperty.Register(nameof(AddedOwnerDescendantInheritsItsRegisteredOwnersCallback), typeof(int), typeof(Original), new PropertyMetadata(1, (_, _) => callbacks.Add("original")));
        property.AddOwner(typeof(Additional), new PropertyMetadata(2, (_, _) => callbacks.Add("additional")));
        property.AddOwner(typeof(AdditionalDerived), new PropertyMetadata(3, (_, _) => callbacks.Add("derived")));
        new AdditionalDerived().SetValue(property, 4);
        await Assert.That(string.Join(",", callbacks)).IsEqualTo("additional,derived");
    }

    [Test]
    public async Task UnrelatedSameNamedBasePropertyDoesNotMergeCallbacks()
    {
        var callbacks = new List<string>();
        var name = nameof(UnrelatedSameNamedBasePropertyDoesNotMergeCallbacks);
        DependencyProperty.Register(name, typeof(int), typeof(Additional), new PropertyMetadata(1, (_, _) => callbacks.Add("different identity")));
        var property = DependencyProperty.Register(name, typeof(int), typeof(Original), new PropertyMetadata(2, (_, _) => callbacks.Add("original")));
        property.AddOwner(typeof(AdditionalDerived), new PropertyMetadata(3, (_, _) => callbacks.Add("additional")));
        new AdditionalDerived().SetValue(property, 4);
        await Assert.That(string.Join(",", callbacks)).IsEqualTo("additional");
    }

    [Test]
    public async Task ReentrantContentReparentToUnsupportedHostClearsFocusSafely()
    {
        var child = new ContentProbe { Focusable = true };
        var unsupportedHost = new DependencyObject();
        bool cleared;
        bool reparented;
        try
        {
            _ = Keyboard.Focus(child);
            child.Focusable = false;
            child.FocusableRead = () => ContentOperations.SetParent(child, unsupportedHost);
            child.Dispatcher.Pump();
            cleared = Keyboard.FocusedElement is null && !child.IsKeyboardFocused;
            reparented = ReferenceEquals(ContentOperations.GetParent(child), unsupportedHost);
        }
        finally
        {
            child.FocusableRead = null;
            _ = Keyboard.Focus(null);
            child.Dispatcher.Pump();
        }

        await Assert.That(cleared).IsTrue();
        await Assert.That(reparented).IsTrue();
    }

    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception exception) { return exception; }
    }

    private sealed class FixedMeasurer : ITextMeasurer
    {
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    private sealed class Probe : UIElement
    {
        internal Action? Cancellation { get; set; }
        internal Action? FocusableRead { get; set; }
        internal void Attach(UIElement child) => AttachVisual(child);
        internal void Detach(UIElement child) => DetachVisual(child);
        protected override void OnPointerCanceled() { base.OnPointerCanceled(); Cancellation?.Invoke(); }
        protected override object GetValueCore(DependencyProperty property)
        {
            if (property == FocusableProperty && FocusableRead is { } callback)
            {
                FocusableRead = null;
                callback();
            }
            return base.GetValueCore(property);
        }
    }

    private sealed class ContentProbe : ContentElement
    {
        internal Action? FocusableRead { get; set; }
        protected override object GetValueCore(DependencyProperty property)
        {
            if (property == FocusableProperty && FocusableRead is { } callback)
            {
                FocusableRead = null;
                callback();
            }
            return base.GetValueCore(property);
        }
    }

    private class Original : DependencyObject;
    private sealed class OriginalDerived : Original;
    private class Additional : DependencyObject;
    private sealed class AdditionalDerived : Additional;
}
