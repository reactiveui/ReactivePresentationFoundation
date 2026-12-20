// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF type shape, property owners and metadata of <see cref="ContentPresenter"/>.</summary>
[NotInParallel]
public sealed class ContentPresenterShapeTests
{
    /// <summary>The binding flags of the fields a type declares itself.</summary>
    private const BindingFlags DeclaredStatic = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>A string with an access key marker.</summary>
    private const string OpenText = "_Open";

    /// <summary>The second item of the items control.</summary>
    private const string SecondItem = "second";

    /// <summary>The number shown as data content.</summary>
    private const int Number = 42;

    /// <summary>The width and height of the layout slot.</summary>
    private const double Extent = 200;

    /// <summary>The number of template changes after the content changed its data type: the first choice, then the release and the new choice.</summary>
    private const int ChangesAfterTypeChange = 3;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A presenter is a framework element, not a control or a content control, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DerivesFromFrameworkElement()
    {
        await Assert.That(typeof(ContentPresenter).BaseType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(typeof(Control).IsAssignableFrom(typeof(ContentPresenter))).IsFalse();
        await Assert.That(typeof(ContentControl).IsAssignableFrom(typeof(ContentPresenter))).IsFalse();
        await Assert.That(typeof(System.Windows.Markup.IAddChild).IsAssignableFrom(typeof(ContentPresenter))).IsFalse();
    }

    /// <summary>The presenter declares the six property identifiers of WPF itself.</summary>
    /// <param name="name">The name of the field.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("ContentProperty")]
    [Arguments("ContentTemplateProperty")]
    [Arguments("ContentTemplateSelectorProperty")]
    [Arguments("ContentStringFormatProperty")]
    [Arguments("ContentSourceProperty")]
    [Arguments("RecognizesAccessKeyProperty")]
    public async Task DeclaresThePropertyIdentifiers(string name)
    {
        var field = typeof(ContentPresenter).GetField(name, DeclaredStatic);
        await Assert.That(field).IsNotNull();
        await Assert.That(field!.IsInitOnly).IsTrue();
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
    }

    /// <summary>The control members of the former base type are gone.</summary>
    /// <param name="name">The name of a member WPF's presenter does not have.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Background")]
    [Arguments("Template")]
    [Arguments("IsTabStop")]
    [Arguments("HasContent")]
    [Arguments("Padding")]
    [Arguments("HorizontalContentAlignment")]
    public async Task HasNoControlMembers(string name) =>
        await Assert.That(typeof(ContentPresenter).GetProperty(name, BindingFlags.Public | BindingFlags.Instance)).IsNull();

    /// <summary>Content, template and selector are the content control properties with the presenter as an added owner; the string format is a property of its own.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PropertyOwnersMatchWpf()
    {
        var content = (DependencyProperty)typeof(ContentPresenter).GetField("ContentProperty", DeclaredStatic)!.GetValue(null)!;
        var template = (DependencyProperty)typeof(ContentPresenter).GetField("ContentTemplateProperty", DeclaredStatic)!.GetValue(null)!;
        var selector = (DependencyProperty)typeof(ContentPresenter).GetField("ContentTemplateSelectorProperty", DeclaredStatic)!.GetValue(null)!;
        var format = (DependencyProperty)typeof(ContentPresenter).GetField("ContentStringFormatProperty", DeclaredStatic)!.GetValue(null)!;
        await Assert.That(content).IsSameReferenceAs(ContentControl.ContentProperty);
        await Assert.That(template).IsSameReferenceAs(ContentControl.ContentTemplateProperty);
        await Assert.That(selector).IsSameReferenceAs(ContentControl.ContentTemplateSelectorProperty);
        await Assert.That(format).IsNotSameReferenceAs(ContentControl.ContentStringFormatProperty);
        await Assert.That(format.OwnerType).IsEqualTo(typeof(ContentPresenter));
        await Assert.That(ContentPresenter.ContentSourceProperty.OwnerType).IsEqualTo(typeof(ContentPresenter));
        await Assert.That(ContentPresenter.RecognizesAccessKeyProperty.OwnerType).IsEqualTo(typeof(ContentPresenter));
    }

    /// <summary>The added owners measure again when the content, the template or the selector changes, and the defaults are those of WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MetadataMatchesWpf()
    {
        foreach (var property in new[] { ContentControl.ContentProperty, ContentControl.ContentTemplateProperty, ContentControl.ContentTemplateSelectorProperty })
        {
            var metadata = property.GetMetadata(typeof(ContentPresenter)) as FrameworkPropertyMetadata;
            await Assert.That(metadata).IsNotNull();
            await Assert.That(metadata!.AffectsMeasure).IsTrue();
            await Assert.That(metadata.DefaultValue).IsNull();
        }

        var presenter = new ContentPresenter();
        await Assert.That(presenter.ContentSource).IsEqualTo("Content");
        await Assert.That(presenter.RecognizesAccessKey).IsFalse();
        await Assert.That(presenter.ContentStringFormat).IsNull();
        await Assert.That(presenter.Focusable).IsFalse();
        await Assert.That(ContentPresenter.ContentSourceProperty.GetMetadata(typeof(ContentPresenter))).IsTypeOf<FrameworkPropertyMetadata>();
        await Assert.That(ContentPresenter.RecognizesAccessKeyProperty.GetMetadata(typeof(ContentPresenter))).IsTypeOf<FrameworkPropertyMetadata>();
    }

    /// <summary>A new presenter has a local data context, as WPF gives every presenter one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NewPresenterHasALocalNullDataContext()
    {
        var presenter = new ContentPresenter();
        await Assert.That(presenter.ReadLocalValue(FrameworkElement.DataContextProperty)).IsNull();
    }

    /// <summary>WPF never serializes the template selector of a presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateSelectorIsNeverSerialized()
    {
        var presenter = new ContentPresenter { ContentTemplateSelector = new FixedSelector(new DataTemplate()) };
        await Assert.That(presenter.ShouldSerializeContentTemplateSelector()).IsFalse();
    }

    /// <summary>String content is presented by a text block that shows the string.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StringContentUsesATextBlock()
    {
        var presenter = Present(new ContentPresenter { Content = OpenText });
        var text = Child<TextBlock>(presenter);
        await Assert.That(text.Text).IsEqualTo(OpenText);
        await Assert.That(presenter.DataContext).IsEqualTo(OpenText);
    }

    /// <summary>A presenter that recognizes access keys presents a string with a marker through access text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RecognizedAccessKeyUsesAccessText()
    {
        var presenter = Present(new ContentPresenter { Content = OpenText, RecognizesAccessKey = true });
        var text = Child<AccessText>(presenter);
        await Assert.That(text.AccessKey).IsEqualTo('O');
        await Assert.That(text.Text).IsEqualTo(OpenText);
    }

    /// <summary>A string without a marker uses the plain string template even when access keys are recognized.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StringWithoutMarkerUsesATextBlock()
    {
        var presenter = Present(new ContentPresenter { Content = "Open", RecognizesAccessKey = true });
        await Assert.That(Child<TextBlock>(presenter).Text).IsEqualTo("Open");
    }

    /// <summary>Gaining or losing a marker changes the template from text to access text and back.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MarkerChangesSwitchTheStringTemplate()
    {
        var presenter = Present(new ContentPresenter { Content = "Open", RecognizesAccessKey = true });
        presenter.Content = "_Save";
        _ = Present(presenter);
        await Assert.That(Child<AccessText>(presenter).AccessKey).IsEqualTo('S');
        presenter.Content = "Close";
        _ = Present(presenter);
        await Assert.That(Child<TextBlock>(presenter).Text).IsEqualTo("Close");
    }

    /// <summary>An element is presented directly and is not given the presenter as its data context source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementContentIsTheChild()
    {
        var border = new Border();
        var presenter = Present(new ContentPresenter { Content = border });
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsSameReferenceAs(border);
    }

    /// <summary>Data without a template is shown as its text, formatted by the string format.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DataContentUsesTheFormattedText()
    {
        var presenter = Present(new ContentPresenter { Content = Number, ContentStringFormat = "[{0}]" });
        await Assert.That(Child<TextBlock>(presenter).Text).IsEqualTo("[42]");
        var formatted = Present(new ContentPresenter { Content = Number, ContentStringFormat = "D4" });
        await Assert.That(Child<TextBlock>(formatted).Text).IsEqualTo("0042");
    }

    /// <summary>A string format applies to string content too.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StringContentUsesTheStringFormat()
    {
        var presenter = Present(new ContentPresenter { Content = "x", ContentStringFormat = "<{0}>" });
        await Assert.That(Child<TextBlock>(presenter).Text).IsEqualTo("<x>");
    }

    /// <summary>A data template keyed by the type of the content is found from the presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ImplicitDataTemplateIsChosen()
    {
        var template = new DataTemplate(typeof(Item)) { VisualTree = new(typeof(Border)) };
        var presenter = new ContentPresenter { Content = new Item() };
        presenter.Resources.Add(new DataTemplateKey(typeof(Item)), template);
        _ = Present(presenter);
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<Border>();
    }

    /// <summary>The protected choice of a derived presenter decides the template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DerivedChoiceDecidesTheTemplate()
    {
        var presenter = Present(new ChoosingPresenter { Content = "text" });
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<Canvas>();
    }

    /// <summary>The template hook reports the first choice, then the release of the old template and the new choice, and nothing for content that keeps the template, as WPF does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHookReportsTheChosenTemplate()
    {
        var presenter = Present(new RecordingPresenter { Content = "a" });
        await Assert.That(presenter.Changes.Count).IsEqualTo(1);
        await Assert.That(presenter.Changes[0].Old).IsNull();
        var stringTemplate = presenter.Changes[0].New;
        await Assert.That(stringTemplate).IsNotNull();

        presenter.Content = "b";
        _ = Present(presenter);
        await Assert.That(presenter.Changes.Count).IsEqualTo(1);

        presenter.Content = Number;
        _ = Present(presenter);
        await Assert.That(presenter.Changes.Count).IsEqualTo(ChangesAfterTypeChange);
        await Assert.That(presenter.Changes[1].Old).IsSameReferenceAs(stringTemplate);
        await Assert.That(presenter.Changes[1].New).IsNull();
        await Assert.That(presenter.Changes[2].Old).IsNull();
        await Assert.That(presenter.Changes[2].New).IsNotNull();
        await Assert.That(presenter.Changes[2].New).IsNotSameReferenceAs(stringTemplate);
    }

    /// <summary>A change of a string to another string keeps the text block and shows the new string.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StringChangeKeepsTheTextBlock()
    {
        var presenter = Present(new ContentPresenter { Content = "a" });
        var text = Child<TextBlock>(presenter);
        presenter.Content = "b";
        _ = Present(presenter);
        await Assert.That(Child<TextBlock>(presenter)).IsSameReferenceAs(text);
        await Assert.That(text.Text).IsEqualTo("b");
        await Assert.That(presenter.DataContext).IsEqualTo("b");
    }

    /// <summary>A content template is used for any content and the content is the data context of its tree.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitTemplateIsUsed()
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new Binding());
        var presenter = Present(new ContentPresenter { Content = "bound", ContentTemplate = new DataTemplate { VisualTree = text } });
        var block = Child<TextBlock>(presenter);
        await Assert.That(block.Text).IsEqualTo("bound");
        await Assert.That(block.TemplatedParent).IsSameReferenceAs(presenter);
    }

    /// <summary>A presenter in a control template takes the content of the control, or its header for the header content source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentSourceAliasesTheTemplatedControl()
    {
        var control = new HeaderedContentControl { Header = "head", Content = "body", Template = HeaderTemplate() };
        _ = control.ApplyTemplate();
        control.Measure(new(Extent, Extent));
        var header = (ContentPresenter)control.Template!.FindName("header", control)!;
        var content = (ContentPresenter)control.Template.FindName("content", control)!;
        await Assert.That(header.Content).IsEqualTo("head");
        await Assert.That(content.Content).IsEqualTo("body");
        await Assert.That(Child<TextBlock>(header).Text).IsEqualTo("head");
        await Assert.That(Child<TextBlock>(content).Text).IsEqualTo("body");
        await Assert.That(header.TemplatedParent).IsSameReferenceAs(control);
    }

    /// <summary>A button template whose presenter recognizes access keys presents the access key of its content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonPresenterRecognizesTheAccessKey()
    {
        var presenterFactory = new FrameworkElementFactory(typeof(ContentPresenter), "presenter");
        presenterFactory.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        var border = new FrameworkElementFactory(typeof(Border));
        border.AppendChild(presenterFactory);
        var button = new Button { Content = "_Save", Template = new(typeof(Button)) { VisualTree = border } };
        _ = button.ApplyTemplate();
        button.Measure(new(Extent, Extent));
        var presenter = (ContentPresenter)button.Template!.FindName("presenter", button)!;
        await Assert.That(Child<AccessText>(presenter).AccessKey).IsEqualTo('S');
    }

    /// <summary>The containers an items control generates for data items are presenters that show the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemsControlContainersPresentTheItems()
    {
        var items = new ItemsControl { ItemsSource = new[] { "first", SecondItem } };
        items.Measure(new(Extent, Extent));
        var container = items.ItemContainerGenerator.ContainerFromIndex(1);
        await Assert.That(container).IsTypeOf<ContentPresenter>();
        var presenter = (ContentPresenter)container!;
        await Assert.That(presenter.Content).IsEqualTo(SecondItem);
        await Assert.That(Child<TextBlock>(presenter).Text).IsEqualTo(SecondItem);
    }

    /// <summary>Lays out an element in the test slot.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="presenter">The element to lay out.</param>
    /// <returns>The same element, laid out.</returns>
    private static T Present<T>(T presenter)
        where T : FrameworkElement
    {
        presenter.Measure(new(Extent, Extent));
        presenter.Arrange(new(0, 0, Extent, Extent));
        return presenter;
    }

    /// <summary>Gets the single visual child of an element.</summary>
    /// <typeparam name="T">The expected type of the child.</typeparam>
    /// <param name="presenter">The parent element.</param>
    /// <returns>The first visual child.</returns>
    private static T Child<T>(FrameworkElement presenter)
        where T : Visual => (T)VisualTreeHelper.GetChild(presenter, 0);

    /// <summary>Creates a template with a header presenter and a content presenter.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate HeaderTemplate()
    {
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        var header = new FrameworkElementFactory(typeof(ContentPresenter), "header");
        header.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        var content = new FrameworkElementFactory(typeof(ContentPresenter), "content");
        panel.AppendChild(header);
        panel.AppendChild(content);
        return new(typeof(HeaderedContentControl)) { VisualTree = panel };
    }

    /// <summary>Data without a template of its own.</summary>
    private sealed class Item
    {
        /// <inheritdoc/>
        public override string ToString() => nameof(Item);
    }

    /// <summary>Selects one fixed template.</summary>
    /// <param name="template">The template.</param>
    private sealed class FixedSelector(DataTemplate template) : DataTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, DependencyObject container) => template;
    }

    /// <summary>A presenter that always chooses a canvas template.</summary>
    private sealed class ChoosingPresenter : ContentPresenter
    {
        /// <summary>The canvas template.</summary>
        private static readonly DataTemplate Canvas = new() { VisualTree = new(typeof(Canvas)) };

        /// <inheritdoc/>
        protected override DataTemplate ChooseTemplate() => Canvas;
    }

    /// <summary>A presenter that records the changes of its chosen template.</summary>
    private sealed class RecordingPresenter : ContentPresenter
    {
        /// <summary>Gets the recorded changes.</summary>
        public List<(DataTemplate? Old, DataTemplate? New)> Changes { get; } = [];

        /// <inheritdoc/>
        protected override void OnTemplateChanged(DataTemplate oldTemplate, DataTemplate newTemplate) => Changes.Add((oldTemplate, newTemplate));
    }
}
