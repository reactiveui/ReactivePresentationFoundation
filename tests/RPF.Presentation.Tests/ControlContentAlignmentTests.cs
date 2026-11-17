// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies content alignment changes actual layout without rewriting child properties.</summary>
public sealed class ControlContentAlignmentTests
{
    /// <summary>The allocated control extent.</summary>
    private const double Extent = 100;

    /// <summary>The child's natural extent.</summary>
    private const double ChildExtent = 20;

    /// <summary>The centered content offset.</summary>
    private const double CenterOffset = 40;

    /// <summary>The trailing content offset.</summary>
    private const double EndOffset = 80;

    /// <summary>The inset of the content of a button: the border and the padding of the Aero2 theme style.</summary>
    private const double ThemeContentInset = 2;

    /// <summary>The thickness of the two sides of the border of the Aero2 theme style of an expander.</summary>
    private const double ExpanderBorders = 2;

    /// <summary>Control and UserControl use separate, nonlocal defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataDefaultsAndEnumValidation()
    {
        var control = new Control();
        var user = new UserControl();
        await Assert.That(control.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(control.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(user.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(user.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Stretch);
        await Assert.That(user.ReadLocalValue(Control.HorizontalContentAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(Control.HorizontalContentAlignmentProperty.GetMetadata(typeof(UserControl)).DefaultValue).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(Control.VerticalContentAlignmentProperty.GetMetadata(typeof(UserControl)).DefaultValue).IsEqualTo(VerticalAlignment.Stretch);
        var metadata = (FrameworkPropertyMetadata)Control.HorizontalContentAlignmentProperty.GetMetadata(typeof(Control));
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        const int UndefinedAlignment = 4;
        await Assert.That(() => control.HorizontalContentAlignment = (HorizontalAlignment)UndefinedAlignment).Throws<ArgumentException>();
        await Assert.That(() => control.VerticalContentAlignment = (VerticalAlignment)(-1)).Throws<ArgumentException>();
        await Assert.That(control.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(control.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Top);
    }

    /// <summary>Changing only owner alignment moves the content presenter of the theme template of a user control, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlignmentMovesDefaultContentAndRetainsChildValues()
    {
        var child = new NaturalContent();
        var control = new UserControl { Content = child, HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Top };
        Layout(control);
        await Assert.That(BoundsIn(child, control)).IsEqualTo(new(0, 0, ChildExtent, ChildExtent));
        control.HorizontalContentAlignment = HorizontalAlignment.Center;
        control.VerticalContentAlignment = VerticalAlignment.Bottom;
        await Assert.That(control.IsMeasureValid).IsTrue();
        control.UpdateLayout();
        await Assert.That(BoundsIn(child, control)).IsEqualTo(new(CenterOffset, EndOffset, ChildExtent, ChildExtent));
        await Assert.That(child.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(child.ReadLocalValue(FrameworkElement.HorizontalAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        control.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        control.VerticalContentAlignment = VerticalAlignment.Stretch;
        Layout(control);
        await Assert.That(child.RenderSize).IsEqualTo(new(Extent, Extent));
    }

    /// <summary>UserControl stretches replacement children and preserves their independent alignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UserControlReplacementAndChildOverrides()
    {
        var previous = new NaturalContent();
        var user = new UserControl { Content = previous };
        Layout(user);
        await Assert.That(previous.RenderSize).IsEqualTo(new(Extent, Extent));
        var next = new NaturalContent { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        user.Content = next;
        Layout(user);
        await Assert.That(next.Bounds).IsEqualTo(new(EndOffset, EndOffset, ChildExtent, ChildExtent));
        await Assert.That(previous.VisualParent).IsNull();
        next.HorizontalAlignment = HorizontalAlignment.Stretch;
        Layout(user);
        await Assert.That(next.RenderSize.Width).IsEqualTo(Extent);
        next.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
        Layout(user);
        await Assert.That(next.RenderSize.Width).IsEqualTo(Extent);
        user.HorizontalContentAlignment = HorizontalAlignment.Left;
        Layout(user);
        await Assert.That(next.RenderSize.Width).IsEqualTo(ChildExtent);
    }

    /// <summary>Both owner and child styles remain below their local overrides; the owner is a user control, whose theme template takes the content alignments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StylesAndLocalClearingAffectActualPlacement()
    {
        var ownerStyle = new Style(typeof(UserControl));
        ownerStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Right));
        ownerStyle.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Bottom));
        var child = new NaturalContent();
        var control = new UserControl { Content = child, Style = ownerStyle };
        Layout(control);
        await Assert.That(BoundsIn(child, control).X).IsEqualTo(EndOffset);
        control.HorizontalContentAlignment = HorizontalAlignment.Left;
        Layout(control);
        await Assert.That(BoundsIn(child, control).X).IsEqualTo(0);
        control.ClearValue(Control.HorizontalContentAlignmentProperty);
        Layout(control);
        await Assert.That(BoundsIn(child, control).X).IsEqualTo(EndOffset);
        var childStyle = new Style(typeof(NaturalContent));
        childStyle.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        child.Style = childStyle;
        Layout(control);
        await Assert.That(child.RenderSize.Width).IsEqualTo(ChildExtent);
        await Assert.That(BoundsIn(child, control).X).IsEqualTo(EndOffset);
        await Assert.That(BoundsIn(child, control).Y).IsEqualTo(EndOffset);
        control.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        Layout(control);
        await Assert.That(child.RenderSize.Width).IsEqualTo(Extent);
        child.HorizontalAlignment = HorizontalAlignment.Left;
        Layout(control);
        await Assert.That(child.RenderSize.Width).IsEqualTo(ChildExtent);
        child.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
        Layout(control);
        await Assert.That(child.RenderSize.Width).IsEqualTo(Extent);
    }

    /// <summary>Owner alignment establishes a slot through the theme template of a user control; child alignment composes inside that slot.</summary>
    /// <param name="ownerAlignment">The owner's alignment on each axis.</param>
    /// <param name="childAlignment">The child's explicit alignment on each axis.</param>
    /// <param name="expectedOffset">The independently specified child position.</param>
    /// <param name="expectedExtent">The independently specified child extent.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HorizontalAlignment.Left, HorizontalAlignment.Left, 0, ChildExtent)]
    [Arguments(HorizontalAlignment.Left, HorizontalAlignment.Center, 0, ChildExtent)]
    [Arguments(HorizontalAlignment.Left, HorizontalAlignment.Right, 0, ChildExtent)]
    [Arguments(HorizontalAlignment.Left, HorizontalAlignment.Stretch, 0, ChildExtent)]
    [Arguments(HorizontalAlignment.Center, HorizontalAlignment.Left, CenterOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Center, HorizontalAlignment.Center, CenterOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Center, HorizontalAlignment.Right, CenterOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Center, HorizontalAlignment.Stretch, CenterOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Right, HorizontalAlignment.Left, EndOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Right, HorizontalAlignment.Center, EndOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Right, HorizontalAlignment.Right, EndOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Right, HorizontalAlignment.Stretch, EndOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Stretch, HorizontalAlignment.Left, 0, ChildExtent)]
    [Arguments(HorizontalAlignment.Stretch, HorizontalAlignment.Center, CenterOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Stretch, HorizontalAlignment.Right, EndOffset, ChildExtent)]
    [Arguments(HorizontalAlignment.Stretch, HorizontalAlignment.Stretch, 0, Extent)]
    public async Task OwnerAndChildAlignmentCompose(HorizontalAlignment ownerAlignment, HorizontalAlignment childAlignment, double expectedOffset, double expectedExtent)
    {
        var child = new NaturalContent { HorizontalAlignment = childAlignment, VerticalAlignment = (VerticalAlignment)childAlignment };
        var control = new UserControl
        {
            Content = child,
            HorizontalContentAlignment = ownerAlignment,
            VerticalContentAlignment = (VerticalAlignment)ownerAlignment,
        };
        Layout(control);
        await Assert.That(BoundsIn(child, control)).IsEqualTo(new(expectedOffset, expectedOffset, expectedExtent, expectedExtent));
        await Assert.That(child.HorizontalAlignment).IsEqualTo(childAlignment);
        await Assert.That(child.VerticalAlignment).IsEqualTo((VerticalAlignment)childAlignment);
    }

    /// <summary>The theme template of a content control is a content presenter alone, which ignores the content alignments, as in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContentControlTemplateIgnoresContentAlignment()
    {
        var child = new NaturalContent();
        var control = new ContentControl { Content = child, HorizontalContentAlignment = HorizontalAlignment.Right, VerticalContentAlignment = VerticalAlignment.Bottom };
        Layout(control);
        var stretched = BoundsIn(child, control);
        child.HorizontalAlignment = HorizontalAlignment.Right;
        Layout(control);

        await Assert.That(stretched).IsEqualTo(new(0, 0, Extent, Extent));
        await Assert.That(BoundsIn(child, control)).IsEqualTo(new(EndOffset, 0, ChildExtent, Extent));
    }

    /// <summary>Button theme centering remains replaceable by an application style.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonThemeCentersWithoutLocalAssignments()
    {
        var child = new NaturalContent();
        var button = new Button { Content = child };
        Layout(button);
        await Assert.That(BoundsIn(child, button)).IsEqualTo(new(CenterOffset, CenterOffset, ChildExtent, ChildExtent));
        await Assert.That(button.ReadLocalValue(Control.HorizontalContentAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        button.Style = style;
        Layout(button);
        await Assert.That(BoundsIn(child, button).X).IsEqualTo(ThemeContentInset);
    }

    /// <summary>The default Window presenter retains a full client slot without changing public property defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowDefaultContentSurfaceRetainsStretch()
    {
        var child = new NaturalContent();
        var window = new Window { Content = child, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        Layout(window);
        await Assert.That(child.RenderSize).IsEqualTo(new(Extent, Extent));
        await Assert.That(window.ReadLocalValue(Control.HorizontalContentAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        window.HorizontalContentAlignment = HorizontalAlignment.Right;
        window.VerticalContentAlignment = VerticalAlignment.Bottom;
        await Assert.That(window.IsArrangeValid).IsTrue();
        Layout(window);
        await Assert.That(child.RenderSize).IsEqualTo(new(Extent, Extent));
        child.HorizontalAlignment = HorizontalAlignment.Right;
        Layout(window);
        await Assert.That(child.RenderSize.Width).IsEqualTo(ChildExtent);
        await Assert.That(child.Bounds.X).IsEqualTo(EndOffset);
    }

    /// <summary>Indicator gutters remain part of the owner's aligned content slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndicatorControlsConsumeContentAlignment()
    {
        foreach (var control in new ContentControl[] { new CheckBox(), new RadioButton() })
        {
            var child = new NaturalContent();
            control.Content = child;
            control.HorizontalContentAlignment = HorizontalAlignment.Right;
            control.VerticalContentAlignment = VerticalAlignment.Bottom;
            Layout(control);
            await Assert.That(BoundsIn(child, control)).IsEqualTo(new(EndOffset, EndOffset, ChildExtent, ChildExtent));
        }
    }

    /// <summary>Nested header hosts retain stretching and main content alignment follows effective owner values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposedPresentersPreserveStretchAndLiveOwnerAlignment()
    {
        var header = new NaturalContent();
        var items = new HeaderedItemsControl { Header = header };
        Layout(items);
        await Assert.That(header.RenderSize.Width).IsEqualTo(Extent);
        var content = new NaturalContent();
        var expander = new Expander { Header = new NaturalContent(), Content = content, IsExpanded = true };
        Layout(expander);
        await Assert.That(content.RenderSize.Width).IsEqualTo(Extent - ExpanderBorders);
        expander.HorizontalContentAlignment = HorizontalAlignment.Right;
        Layout(expander);

        // The presenter of the content is right aligned in the dock panel of the template, inside the border.
        await Assert.That(((UIElement)content.VisualParent!).Bounds.X).IsEqualTo(EndOffset - ExpanderBorders);
        await Assert.That(content.RenderSize.Width).IsEqualTo(ChildExtent);
    }

    /// <summary>Custom templates opt into owner alignment through ordinary TemplateBinding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplatesOwnTheirLayoutAndLiveBindings()
    {
        ContentPresenter? presenter = null;
        var control = new ContentControl
        {
            Content = new NaturalContent(),
            HorizontalContentAlignment = HorizontalAlignment.Right,
            VerticalContentAlignment = VerticalAlignment.Bottom,
            Template = new()
            {
                Factory = owner =>
                {
                    presenter = new();
                    _ = presenter.SetTemplateBinding(nameof(FrameworkElement.HorizontalAlignment), new(nameof(Control.HorizontalContentAlignment))
                    {
                        RelativeSource = new(RelativeSourceMode.TemplatedParent),
                    });
                    _ = presenter.SetTemplateBinding(nameof(FrameworkElement.VerticalAlignment), new(nameof(Control.VerticalContentAlignment))
                    {
                        RelativeSource = new(RelativeSourceMode.TemplatedParent),
                    });
                    return presenter;
                },
            },
        };
        Layout(control);
        await Assert.That(presenter!.Bounds).IsEqualTo(new(EndOffset, EndOffset, ChildExtent, ChildExtent));
        control.HorizontalContentAlignment = HorizontalAlignment.Left;
        Layout(control);
        await Assert.That(presenter.Bounds.X).IsEqualTo(0);
        var independent = new NaturalContent();
        control.Template = new() { Factory = _ => independent };
        Layout(control);
        control.HorizontalContentAlignment = HorizontalAlignment.Right;
        await Assert.That(control.IsArrangeValid).IsTrue();
        await Assert.That(independent.IsArrangeValid).IsTrue();
        Layout(control);
        await Assert.That(independent.RenderSize).IsEqualTo(new(Extent, Extent));
        await Assert.That(presenter.VisualParent).IsNull();
    }

    /// <summary>Reentrant factory changes and content retirement keep the new alignment effective.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantContentFactoryAndDetachRemainCoherent()
    {
        var user = new UserControl { OverridesDefaultStyle = true };
        var child = new NaturalContent();
        user.Content = "data";
        user.ContentTemplate = new()
        {
            Factory = _ =>
            {
                user.HorizontalContentAlignment = HorizontalAlignment.Right;
                user.VerticalContentAlignment = VerticalAlignment.Bottom;
                return child;
            },
        };
        Layout(user);
        await Assert.That(child.Bounds).IsEqualTo(new(EndOffset, EndOffset, ChildExtent, ChildExtent));
        user.ContentTemplate = null;
        user.Content = null;
        user.HorizontalContentAlignment = HorizontalAlignment.Left;
        Layout(user);
        await Assert.That(child.VisualParent).IsNull();
        await Assert.That(user.VisualChildren.Count).IsEqualTo(0);
    }

    /// <summary>Cross-thread reads and writes retain dispatcher affinity without changing stored values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlignmentAccessRequiresOwnerThread()
    {
        var control = new UserControl();
        Exception? readFailure = null;
        Exception? writeFailure = null;
        var worker = new Thread(() =>
        {
            try
            {
                _ = control.HorizontalContentAlignment;
            }
            catch (Exception exception)
            {
                readFailure = exception;
            }

            try
            {
                control.VerticalContentAlignment = VerticalAlignment.Bottom;
            }
            catch (Exception exception)
            {
                writeFailure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        const int OwnerJoinSeconds = 5;
        if (!worker.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Alignment affinity worker did not finish.");
        }

        await Assert.That(readFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(control.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Stretch);
    }

    /// <summary>Gets the bounds of an element in the coordinates of an ancestor, such as the control whose template holds it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ancestor">The ancestor.</param>
    /// <returns>The bounds.</returns>
    private static Rect BoundsIn(FrameworkElement element, Visual ancestor) =>
        new(element.TranslatePoint(default, (UIElement)ancestor), element.RenderSize);

    /// <summary>Runs ordinary public layout.</summary>
    /// <param name="control">The measured control.</param>
    private static void Layout(Control control)
    {
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
        control.UpdateLayout();
    }

    /// <summary>Supplies natural size while accepting the parent's allocated arrange size.</summary>
    private sealed class NaturalContent : FrameworkElement
    {
        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => new(ChildExtent, ChildExtent);
    }
}
