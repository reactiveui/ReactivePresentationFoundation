// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the style that PresentationUI gives <see cref="StickyNoteControl"/>: its key, the resources of the note and the named parts of its templates.</summary>
[NotInParallel]
public sealed class StickyNoteStyleTests
{
    /// <summary>The default width of the icon.</summary>
    private const double IconWidth = 40;

    /// <summary>The default height of the icon.</summary>
    private const double IconHeight = 30;

    /// <summary>The width and height of a collapsed note.</summary>
    private const double CollapsedSize = 16;

    /// <summary>The width of an expanded note.</summary>
    private const double ExpandedWidth = 220;

    /// <summary>The height of an expanded note.</summary>
    private const double ExpandedHeight = 169;

    /// <summary>The width of the host.</summary>
    private const double HostSize = 400;

    /// <summary>The names of the resources of the sticky note that are styles.</summary>
    private static readonly string[] StyleIds =
    [
        "StickyNoteControlStyleKey",
        "StickyNoteButtonStyleKey",
        "StickyNoteTitleThumbStyleKey",
        "StickyNoteResizeBottomRightThumbStyleKey",
        "StickyNoteCloseButtonStyleKey",
        "StickyNoteIconFocusVisualStyleKey",
    ];

    /// <summary>The names of the resources of the sticky note that are templates.</summary>
    private static readonly string[] TemplateIds = ["StickyNoteExpandedTextTemplate", "StickyNoteExpandedInkTemplate", "StickyNoteIconTemplate"];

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

    /// <summary>The default style key of the note is the component key of PresentationUI.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyIsThePresentationUIKey()
    {
        await Assert.That(DefaultStyleKey(Create(StickyNoteType.Text, false))).IsEqualTo(new ComponentResourceKey(typeof(PresentationUIStyleResources), "StickyNoteControlStyleKey"));
    }

    /// <summary>The styles, the templates and the icon size of the note resolve through their keys.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ResourcesResolveThroughTheirKeys()
    {
        foreach (var id in StyleIds)
        {
            await Assert.That(new FrameworkElement().TryFindResource(Key(id)) as Style).IsNotNull();
        }

        foreach (var id in TemplateIds)
        {
            await Assert.That(new FrameworkElement().TryFindResource(Key(id)) as ControlTemplate).IsNotNull();
        }

        await Assert.That(new FrameworkElement().TryFindResource(Key("StickyNoteDefaultIconWidth"))).IsEqualTo(IconWidth);
        await Assert.That(new FrameworkElement().TryFindResource(Key("StickyNoteDefaultIconHeight"))).IsEqualTo(IconHeight);
    }

    /// <summary>A collapsed note is a small icon with the button of the icon template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CollapsedNoteShowsTheIconButton()
    {
        var note = Host(Create(StickyNoteType.Text, false));
        await Assert.That(Part<Button>(note, "PART_IconButton")).IsNotNull();
        await Assert.That(note.Width).IsEqualTo(CollapsedSize);
    }

    /// <summary>An expanded note with text has the named parts that the control looks for, and the size of an expanded note.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExpandedTextNoteHasTheNamedParts()
    {
        var note = Host(Create(StickyNoteType.Text, true));
        await Assert.That(Part<Thumb>(note, "PART_TitleThumb")).IsNotNull();
        await Assert.That(Part<Button>(note, "PART_CloseButton")).IsNotNull();
        await Assert.That(Part<MenuItem>(note, "PART_CopyMenuItem").Command).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(Part<MenuItem>(note, "PART_PasteMenuItem").Command).IsSameReferenceAs(ApplicationCommands.Paste);
        await Assert.That(Part<Separator>(note, "PART_ClipboardSeparator")).IsNotNull();
        await Assert.That(Part<MenuItem>(note, "PART_DeleteMenuItem").Command).IsSameReferenceAs(StickyNoteControl.DeleteNoteCommand);
        await Assert.That(Part<RichTextBox>(note, "PART_ContentControl")).IsNotNull();
        await Assert.That(Part<Thumb>(note, "PART_ResizeBottomRightThumb")).IsNotNull();
        await Assert.That(note.Width).IsEqualTo(ExpandedWidth);
        await Assert.That(note.Height).IsEqualTo(ExpandedHeight);
    }

    /// <summary>The note takes the ink template when it holds ink, with the ink menu items and an ink canvas.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExpandedInkNoteHasTheInkParts()
    {
        var note = Host(Create(StickyNoteType.Ink, true));
        await Assert.That(Part<InkCanvas>(note, "PART_ContentControl")).IsNotNull();
        await Assert.That(Part<MenuItem>(note, "PART_InkMenuItem").Command).IsSameReferenceAs(StickyNoteControl.InkCommand);
        await Assert.That(Part<MenuItem>(note, "PART_InkMenuItem").CommandParameter).IsEqualTo(InkCanvasEditingMode.Ink);
        await Assert.That(Part<MenuItem>(note, "PART_SelectMenuItem").CommandParameter).IsEqualTo(InkCanvasEditingMode.Select);
        await Assert.That(Part<MenuItem>(note, "PART_EraseMenuItem").CommandParameter).IsEqualTo(InkCanvasEditingMode.EraseByStroke);
        await Assert.That(Part<Thumb>(note, "PART_TitleThumb")).IsNotNull();
    }

    /// <summary>Reads the default style key of a note, which is protected.</summary>
    /// <param name="note">The note.</param>
    /// <returns>The key.</returns>
    private static object? DefaultStyleKey(StickyNoteControl note) =>
        typeof(FrameworkElement).GetProperty(nameof(DefaultStyleKey), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(note);

    /// <summary>Creates a note, which the annotation service does in WPF because the constructors of the control are not public.</summary>
    /// <param name="type">The type of the note.</param>
    /// <param name="expanded">Whether the note is expanded.</param>
    /// <returns>The note.</returns>
    private static StickyNoteControl Create(StickyNoteType type, bool expanded)
    {
        var note = (StickyNoteControl)Activator.CreateInstance(typeof(StickyNoteControl), BindingFlags.Instance | BindingFlags.NonPublic, null, [type], null)!;
        note.IsExpanded = expanded;
        return note;
    }

    /// <summary>Creates the key of a resource of the PresentationUI assembly.</summary>
    /// <param name="id">The resource identifier.</param>
    /// <returns>The key.</returns>
    private static ComponentResourceKey Key(string id) => new(typeof(PresentationUIStyleResources), id);

    /// <summary>Puts a note in a grid and runs the layout pass.</summary>
    /// <param name="note">The note.</param>
    /// <returns>The note, hosted.</returns>
    private static StickyNoteControl Host(StickyNoteControl note)
    {
        var host = new Grid { Width = HostSize, Height = HostSize };
        _ = host.Children.Add(note);
        host.Measure(new(HostSize, HostSize));
        host.Arrange(new(0, 0, HostSize, HostSize));
        host.UpdateLayout();
        return note;
    }

    /// <summary>Finds a named part of the template of the note.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="note">The note.</param>
    /// <param name="name">The name.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(StickyNoteControl note, string name)
        where T : class => (T)note.Template!.FindName(name, note)!;
}
#endif
