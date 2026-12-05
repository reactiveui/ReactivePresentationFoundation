// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks the behaviour of sticky notes that annotations create: their text and ink are saved in the annotation, they can be moved, resized, collapsed and deleted.</summary>
[NotInParallel]
public sealed class StickyNoteBehaviorTests
{
    /// <summary>The name of the part of the template that holds the text or the ink.</summary>
    private const string ContentName = "PART_ContentControl";

    /// <summary>The text that the tests type.</summary>
    private const string TypedText = "remember this";

    /// <summary>The distance that the tests drag a thumb to the right.</summary>
    private const double DragX = 10;

    /// <summary>The distance that the tests drag a thumb down.</summary>
    private const double DragY = 5;

    /// <summary>The distance that the tests resize the width.</summary>
    private const double GrowX = 20;

    /// <summary>The distance that the tests resize the height.</summary>
    private const double GrowY = 12;

    /// <summary>The width that the test shrinks a note to, which is less than its minimum width and keeps its right edge on the page.</summary>
    private const double SmallWidth = 100;

    /// <summary>The height that the test shrinks a note to, which is less than its minimum height.</summary>
    private const double SmallHeight = 40;

    /// <summary>The RTF that the paste tests paste.</summary>
    private const string PastedRtf = "{\\rtf1\\ansi Pasted}";

    /// <summary>The number of notes that the tests with several notes create.</summary>
    private const int TwoNotes = 2;

    /// <summary>The bytes of an image that the paste tests paste.</summary>
    private static readonly byte[] ImageBytes = [1];

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>Text that is typed into a note is saved in a cargo resource of the annotation, and a note that is created for the annotation again shows it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TypedTextIsSavedAndShownAgain()
    {
        var fixture = CreateFixture(false);
        var box = Part<RichTextBox>(fixture.Note, ContentName);

        new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text = TypedText;

        await Assert.That(Cargo(fixture.Annotation, "Text Data")).IsNotNull();
        var second = ShowAgain(fixture);
        await Assert.That(new TextRange(Part<RichTextBox>(second, ContentName).Document.ContentStart, Part<RichTextBox>(second, ContentName).Document.ContentEnd).Text.Trim()).IsEqualTo(TypedText);
    }

    /// <summary>Strokes that are drawn in an ink note are saved in a cargo resource of the annotation, and a note that is created for the annotation again shows them.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DrawnInkIsSavedAndShownAgain()
    {
        var fixture = CreateFixture(true);
        var canvas = Part<InkCanvas>(fixture.Note, ContentName);

        canvas.Strokes.Add(new Stroke(new StylusPointCollection { new StylusPoint(1, 1), new StylusPoint(DragX, DragX) }));

        await Assert.That(Cargo(fixture.Annotation, "Ink Data")).IsNotNull();
        var second = ShowAgain(fixture);
        await Assert.That(Part<InkCanvas>(second, ContentName).Strokes.Count).IsEqualTo(1);
    }

    /// <summary>The close button collapses the note, which is saved, and the button of the icon expands it again.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheCloseButtonCollapsesTheNoteAndTheIconExpandsIt()
    {
        var fixture = CreateFixture(false);

        Part<Button>(fixture.Note, "PART_CloseButton").RaiseEvent(new(ButtonBase.ClickEvent));

        await Assert.That(fixture.Note.IsExpanded).IsFalse();
        await Assert.That(MetaData(fixture.Annotation).GetAttribute("IsExpanded")).IsEqualTo("False");
        Host.Layout(fixture.Viewer);
        Part<Button>(fixture.Note, "PART_IconButton").RaiseEvent(new(ButtonBase.ClickEvent));
        await Assert.That(fixture.Note.IsExpanded).IsTrue();
        await Assert.That(MetaData(fixture.Annotation).GetAttribute("IsExpanded")).IsEqualTo("True");
    }

    /// <summary>Dragging the title thumb moves the note, and the offset is saved when the drag is completed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingTheTitleMovesTheNoteAndSavesTheOffset()
    {
        var fixture = CreateFixture(false);
        var thumb = Part<Thumb>(fixture.Note, "PART_TitleThumb");

        thumb.RaiseEvent(new DragDeltaEventArgs(DragX, DragY) { RoutedEvent = Thumb.DragDeltaEvent });
        thumb.RaiseEvent(new DragCompletedEventArgs(DragX, DragY, false) { RoutedEvent = Thumb.DragCompletedEvent });

        var meta = MetaData(fixture.Annotation);
        await Assert.That(meta.GetAttribute("Left", Host.BaseNamespace)).IsEqualTo(DragX.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(meta.GetAttribute("Top", Host.BaseNamespace)).IsEqualTo(DragY.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Dragging the resize thumb resizes the note, and the size is saved when the drag is completed.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DraggingTheResizeThumbResizesTheNoteAndSavesTheSize()
    {
        var fixture = CreateFixture(false);
        var thumb = Part<Thumb>(fixture.Note, "PART_ResizeBottomRightThumb");
        var width = fixture.Note.Width;
        var height = fixture.Note.Height;

        thumb.RaiseEvent(new DragDeltaEventArgs(GrowX, GrowY) { RoutedEvent = Thumb.DragDeltaEvent });
        thumb.RaiseEvent(new DragCompletedEventArgs(GrowX, GrowY, false) { RoutedEvent = Thumb.DragCompletedEvent });

        await Assert.That(fixture.Note.Width).IsEqualTo(width + GrowX);
        await Assert.That(fixture.Note.Height).IsEqualTo(height + GrowY);
        var meta = MetaData(fixture.Annotation);
        await Assert.That(meta.GetAttribute("Width", Host.BaseNamespace)).IsEqualTo((width + GrowX).ToString(System.Globalization.CultureInfo.InvariantCulture));
        await Assert.That(meta.GetAttribute("Height", Host.BaseNamespace)).IsEqualTo((height + GrowY).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>A note does not become smaller than its minimum size.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ANoteStaysAtLeastItsMinimumSize()
    {
        var fixture = CreateFixture(false);

        Part<Thumb>(fixture.Note, "PART_ResizeBottomRightThumb")
            .RaiseEvent(new DragDeltaEventArgs(SmallWidth - fixture.Note.Width, SmallHeight - fixture.Note.Height) { RoutedEvent = Thumb.DragDeltaEvent });

        await Assert.That(fixture.Note.Width).IsEqualTo(fixture.Note.MinWidth);
        await Assert.That(fixture.Note.Height).IsEqualTo(fixture.Note.MinHeight);
    }

    /// <summary>The delete command of a note deletes its annotation from the store, which removes the note.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheDeleteCommandDeletesTheAnnotation()
    {
        var fixture = CreateFixture(false);

        await Assert.That(StickyNoteControl.DeleteNoteCommand.CanExecute(null, fixture.Note)).IsTrue();
        StickyNoteControl.DeleteNoteCommand.Execute(null, fixture.Note);

        await Assert.That(fixture.Store.GetAnnotation(fixture.Annotation.Id)).IsNull();
        await Assert.That(FindAll<StickyNoteControl>(Host.Root(fixture.Viewer)).Count).IsEqualTo(0);
    }

    /// <summary>The ink command needs a note with ink, and checks the item of the ink menu of its mode.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheInkCommandWorksForInkNotes()
    {
        var text = CreateFixture(false);
        var ink = CreateFixture(true);

        await Assert.That(StickyNoteControl.InkCommand.CanExecute(InkCanvasEditingMode.Select, text.Note)).IsFalse();
        await Assert.That(StickyNoteControl.InkCommand.CanExecute(InkCanvasEditingMode.Select, ink.Note)).IsTrue();
        StickyNoteControl.InkCommand.Execute(InkCanvasEditingMode.Select, ink.Note);

        await Assert.That(Part<MenuItem>(ink.Note, "PART_SelectMenuItem").IsChecked).IsTrue();
        await Assert.That(Part<MenuItem>(ink.Note, "PART_InkMenuItem").IsChecked).IsFalse();
    }

    /// <summary>Pressing in a note brings it in front of the other notes.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PressingInANoteBringsItToTheFront()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        _ = AnnotationHelper.CreateTextStickyNoteForSelection(service, "first");
        _ = Host.SelectText(viewer.Selection!, 1, 0, Host.Delta.Length);
        _ = AnnotationHelper.CreateTextStickyNoteForSelection(service, "second");
        Host.Layout(viewer);
        var notes = FindAll<StickyNoteControl>(Host.Root(viewer));
        await Assert.That(notes.Count).IsEqualTo(TwoNotes);
        var back = notes.Find(static note => note.Author == "first")!;
        var front = notes.Find(static note => note.Author == "second")!;
        await Assert.That(FindAll<StickyNoteControl>(Host.Root(viewer)).IndexOf(front)).IsGreaterThan(FindAll<StickyNoteControl>(Host.Root(viewer)).IndexOf(back));

        back.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent, Source = back });

        await Assert.That(FindAll<StickyNoteControl>(Host.Root(viewer)).IndexOf(back)).IsGreaterThan(FindAll<StickyNoteControl>(Host.Root(viewer)).IndexOf(front));
    }

    /// <summary>An editing mode that the ink canvas sets itself is copied back to the note, so that the menu shows it: the two way coupling of WPF.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnEditingModeThatTheInkCanvasSetsItselfIsShownInTheMenu()
    {
        var fixture = CreateFixture(true);

        Part<InkCanvas>(fixture.Note, ContentName).EditingMode = InkCanvasEditingMode.EraseByStroke;

        await Assert.That(Part<MenuItem>(fixture.Note, "PART_EraseMenuItem").IsChecked).IsTrue();
        await Assert.That(Part<MenuItem>(fixture.Note, "PART_InkMenuItem").IsChecked).IsFalse();
        StickyNoteControl.InkCommand.Execute(InkCanvasEditingMode.Select, fixture.Note);
        await Assert.That(Part<MenuItem>(fixture.Note, "PART_SelectMenuItem").IsChecked).IsTrue();
        await Assert.That(Part<MenuItem>(fixture.Note, "PART_EraseMenuItem").IsChecked).IsFalse();
    }

    /// <summary>RTF that is pasted into a text note becomes XAML.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PastedRtfBecomesXaml()
    {
        var fixture = CreateFixture(false);
        DataObject data = new();
        data.SetData(DataFormats.Rtf, PastedRtf);
        DataObjectPastingEventArgs args = new(data, false, DataFormats.Rtf);

        Part<RichTextBox>(fixture.Note, ContentName).RaiseEvent(args);

        await Assert.That(args.CommandCancelled).IsFalse();
        await Assert.That(args.FormatToApply).IsEqualTo(DataFormats.Xaml);
        await Assert.That(args.DataObject.GetData(DataFormats.Xaml) as string).Contains("Pasted");
    }

    /// <summary>An image that is pasted into a text note is refused, and XAML is chosen over a XAML package.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PastedImagesAreRefusedAndXamlIsPreferredOverAPackage()
    {
        var fixture = CreateFixture(false);
        var box = Part<RichTextBox>(fixture.Note, ContentName);
        DataObject image = new();
        image.SetData(DataFormats.Bitmap, ImageBytes);
        DataObjectPastingEventArgs imageArgs = new(image, false, DataFormats.Bitmap);
        DataObject package = new();
        package.SetData(DataFormats.XamlPackage, new MemoryStream());
        package.SetData(DataFormats.Xaml, "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" />");
        DataObjectPastingEventArgs packageArgs = new(package, false, DataFormats.XamlPackage);
        DataObject text = new();
        text.SetData(DataFormats.UnicodeText, TypedText);
        DataObjectPastingEventArgs textArgs = new(text, false, DataFormats.UnicodeText);

        box.RaiseEvent(imageArgs);
        box.RaiseEvent(packageArgs);
        box.RaiseEvent(textArgs);

        await Assert.That(imageArgs.CommandCancelled).IsTrue();
        await Assert.That(packageArgs.FormatToApply).IsEqualTo(DataFormats.Xaml);
        await Assert.That(textArgs.CommandCancelled).IsFalse();
        await Assert.That(textArgs.FormatToApply).IsEqualTo(DataFormats.UnicodeText);
    }

    /// <summary>RTF that is pasted from the clipboard into a text note becomes XAML, so the paste restrictions of the note apply to a clipboard paste, not only to a raised event.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RtfPastedFromTheClipboardIsInsertedAsXaml()
    {
        _ = InMemoryClipboardBackend.Install();
        var fixture = CreateFixture(false);
        var box = Part<RichTextBox>(fixture.Note, ContentName);
        DataObject data = new();
        data.SetData(DataFormats.Rtf, PastedRtf);
        Clipboard.SetDataObject(data);

        box.Paste();

        await Assert.That(new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text).Contains("Pasted");
    }

    /// <summary>An image that is pasted from the clipboard into a text note is refused, so the note keeps no content.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnImagePastedFromTheClipboardIsRefused()
    {
        _ = InMemoryClipboardBackend.Install();
        var fixture = CreateFixture(false);
        var box = Part<RichTextBox>(fixture.Note, ContentName);
        DataObject data = new();
        data.SetData(DataFormats.Bitmap, ImageBytes);
        Clipboard.SetDataObject(data);

        // The handler of the note was added first, so this one sees what the note decided.
        var cancelled = false;
        DataObject.AddPastingHandler(box, (_, e) => cancelled = e.CommandCancelled);
        box.Paste();

        await Assert.That(cancelled).IsTrue();
    }

    /// <summary>A request of a note to be brought into view makes the annotated element bring the area of the note into view.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ARequestToBringANoteIntoViewReachesTheAnnotatedElement()
    {
        var fixture = CreateFixture(false);
        List<Rect> requests = [];
        fixture.Viewer.RequestBringIntoView += (_, e) => requests.Add(e.TargetRect);

        fixture.Note.BringIntoView();
        Host.RunBackground(fixture.Viewer);

        await Assert.That(requests.Exists(static rectangle => !rectangle.IsEmpty)).IsTrue();
    }

    /// <summary>A note refuses an annotation that holds both ink and text, as WPF does.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ANoteRefusesAnAnnotationWithInkAndText()
    {
        var fixture = CreateFixture(false);
        var box = Part<RichTextBox>(fixture.Note, ContentName);
        new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text = TypedText;
        var inkElement = new System.Xml.XmlDocument().CreateElement("anb", "Ink", "http://schemas.microsoft.com/windows/annotations/2003/11/base");
        var ink = new AnnotationResource("Ink Data");
        ink.Contents.Add(inkElement);
        fixture.Annotation.Cargos.Add(ink);
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        Exception? failure = null;
        try
        {
            service.Enable(fixture.Store);
            Host.RunBackground(viewer);
        }
        catch (ArgumentException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.Message).Contains("ink strokes and text");
    }

    /// <summary>Creates a viewer with a service and a note over a word of its text.</summary>
    /// <param name="ink">True to create an ink note.</param>
    /// <returns>The viewer, the service, the store, the annotation and the note.</returns>
    private static Fixture CreateFixture(bool ink)
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, Host.AlphaSpace.Length, Host.Beta.Length);
        var annotation = ink ? AnnotationHelper.CreateInkStickyNoteForSelection(service, "Ada") : AnnotationHelper.CreateTextStickyNoteForSelection(service, "Ada");
        Host.Layout(viewer);
        return new(viewer, service, store, annotation, FindAll<StickyNoteControl>(Host.Root(viewer))[0]);
    }

    /// <summary>Shows the annotation of a fixture in another viewer that has a service on the same store, and gives the note that it creates.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <returns>The note of the other viewer.</returns>
    private static StickyNoteControl ShowAgain(Fixture fixture)
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        service.Enable(fixture.Store);
        Host.RunBackground(viewer);
        Host.Layout(viewer);
        return FindAll<StickyNoteControl>(Host.Root(viewer))[0];
    }

    /// <summary>Finds a cargo resource of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="name">The name of the resource.</param>
    /// <returns>The resource, or null.</returns>
    private static AnnotationResource? Cargo(Annotation annotation, string name)
    {
        foreach (var cargo in annotation.Cargos)
        {
            if (cargo.Name == name)
            {
                return cargo;
            }
        }

        return null;
    }

    /// <summary>Gets the meta data element of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <returns>The element.</returns>
    private static System.Xml.XmlElement MetaData(Annotation annotation) => Cargo(annotation, "Meta Data")!.Contents[0];

    /// <summary>Finds a named part of the template of the note.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="note">The note.</param>
    /// <param name="name">The name.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(StickyNoteControl note, string name)
        where T : class => (T)note.Template!.FindName(name, note)!;

    /// <summary>Collects the elements of a type in the visual tree below an element.</summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="root">The element.</param>
    /// <returns>The elements, in tree order.</returns>
    private static List<T> FindAll<T>(DependencyObject root)
        where T : DependencyObject
    {
        List<T> found = [];
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                found.Add(match);
            }

            found.AddRange(FindAll<T>(child));
        }

        return found;
    }

    /// <summary>A viewer with an annotation service and a note.</summary>
    /// <param name="Viewer">The viewer.</param>
    /// <param name="Service">The service.</param>
    /// <param name="Store">The store.</param>
    /// <param name="Annotation">The annotation of the note.</param>
    /// <param name="Note">The note.</param>
    private sealed record Fixture(FlowDocumentScrollViewer Viewer, AnnotationService Service, AnnotationStore Store, Annotation Annotation, StickyNoteControl Note);
}
#endif
