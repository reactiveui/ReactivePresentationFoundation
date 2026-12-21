// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Tests for members whose declared shape was aligned with the WPF 11 reference assemblies.</summary>
public class WpfContractParityTests
{
    /// <summary>The longest time a rendering notification may take to arrive.</summary>
    private const int RenderingTimeoutMilliseconds = 5000;

    /// <summary>The number of inlines the paragraph holds after markup children are added.</summary>
    private const int ExpectedInlineCount = 3;

    /// <summary>The number of blocks the section holds after markup children are added.</summary>
    private const int ExpectedBlockCount = 2;

    /// <summary>The view size reported when all content is visible.</summary>
    private const double FullViewSize = 100;

    /// <summary>Verifies the static rendering event delivers frames on the subscribing dispatcher and stops when unsubscribed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CompositionTargetRenderingIsStaticAndRaisesFrames()
    {
        object? sender = null;
        EventArgs? received = null;
        var frame = new DispatcherFrame();
        var timeout = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(RenderingTimeoutMilliseconds) };
        timeout.Tick += (_, _) => frame.Continue = false;

        void OnRendering(object? source, EventArgs args)
        {
            sender = source;
            received = args;
            frame.Continue = false;
        }

        CompositionTarget.Rendering += OnRendering;
        timeout.Start();
        Dispatcher.PushFrame(frame);
        timeout.Stop();
        CompositionTarget.Rendering -= OnRendering;

        await Assert.That(sender).IsSameReferenceAs(Dispatcher.CurrentDispatcher);
        await Assert.That(received).IsTypeOf<RenderingEventArgs>();
    }

    /// <summary>Verifies the invalid-shader event is static and accepts handlers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PixelShaderInvalidShaderEventIsStatic()
    {
        var raised = false;
        EventHandler handler = (_, _) => raised = true;
        PixelShader.InvalidPixelShaderEncountered += handler;
        PixelShader.InvalidPixelShaderEncountered -= handler;
        await Assert.That(raised).IsFalse();
    }

    /// <summary>Verifies keyboard-focus event data derives from keyboard event data and dispatches to its typed handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardFocusChangedEventArgsIsKeyboardEventArgs()
    {
        var element = new Button();
        KeyboardFocusChangedEventArgs? received = null;
        element.GotKeyboardFocus += (_, args) => received = args;
        var args = new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, element) { RoutedEvent = Keyboard.GotKeyboardFocusEvent };
        element.RaiseEvent(args);

        KeyboardEventArgs keyboardArgs = args;
        await Assert.That(keyboardArgs.KeyboardDevice).IsSameReferenceAs(Keyboard.PrimaryDevice);
        await Assert.That(received).IsSameReferenceAs(args);
        await Assert.That(received!.NewFocus).IsSameReferenceAs(element);
    }

    /// <summary>Verifies bitmap images clone to their own type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapImageCloneReturnsBitmapImage()
    {
        var image = new BitmapImage();
        BitmapImage clone = image.Clone();
        BitmapImage current = image.CloneCurrentValue();
        await Assert.That(clone).IsNotSameReferenceAs(image);
        await Assert.That(current).IsNotSameReferenceAs(image);
    }

    /// <summary>Verifies the declared shape of types that WPF seals or declares abstract.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeclaredTypeShapesMatchWpf()
    {
        await Assert.That(typeof(Visual).IsAbstract).IsTrue();
        await Assert.That(typeof(Brushes).IsSealed && !typeof(Brushes).IsAbstract).IsTrue();
        await Assert.That(typeof(AccessKeyManager).IsSealed && !typeof(AccessKeyManager).IsAbstract).IsTrue();
        await Assert.That(typeof(IAnimatable).IsAssignableFrom(typeof(ContentElement))).IsTrue();
        await Assert.That(typeof(IAnimatable).IsAssignableFrom(typeof(Paragraph))).IsTrue();
    }

    /// <summary>Verifies a model visual accepts child visuals from markup and rejects other content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ModelVisual3DAddsMarkupChildren()
    {
        var parent = new ModelVisual3D();
        var child = new ModelVisual3D();
        IAddChild markup = parent;
        markup.AddChild(child);
        markup.AddText("  ");

        await Assert.That(parent.Children.Count).IsEqualTo(1);
        await Assert.That(parent.Children[0]).IsSameReferenceAs(child);
        await Assert.That(() => markup.AddChild(new())).Throws<ArgumentException>();
        await Assert.That(() => markup.AddText("text")).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies flow content places markup children in the collection its schema allows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextElementsAddMarkupChildren()
    {
        var paragraph = new Paragraph();
        IAddChild paragraphMarkup = paragraph;
        paragraphMarkup.AddText("one");
        paragraphMarkup.AddChild(new Bold());
        paragraphMarkup.AddChild(new Button());

        var section = new Section();
        IAddChild sectionMarkup = section;
        sectionMarkup.AddChild(paragraph);
        sectionMarkup.AddText("two");
        sectionMarkup.AddText("   ");

        var list = new List();
        var item = new ListItem();
        ((IAddChild)list).AddChild(item);

        var run = new Run("a");
        ((IAddChild)run).AddText("b");

        await Assert.That(paragraph.Inlines.Count).IsEqualTo(ExpectedInlineCount);
        await Assert.That(paragraph.Inlines.LastInline).IsTypeOf<InlineUIContainer>();
        await Assert.That(section.Blocks.Count).IsEqualTo(ExpectedBlockCount);
        await Assert.That(list.ListItems.Count).IsEqualTo(1);
        await Assert.That(run.Text).IsEqualTo("ab");
        await Assert.That(() => ((IAddChild)list).AddChild(new Run())).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)list).AddText("text")).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies controls accept their single markup child and reject invalid content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlsAddMarkupChildren()
    {
        var popup = new Popup();
        var popupChild = new Button();
        ((IAddChild)popup).AddChild(popupChild);
        await Assert.That(popup.Child).IsSameReferenceAs(popupChild);
        ((IAddChild)popup).AddText("label");
        await Assert.That(((TextBlock)popup.Child!).Text).IsEqualTo("label");

        var textBox = new TextBox();
        ((IAddChild)textBox).AddText("abc");
        await Assert.That(textBox.Text).IsEqualTo("abc");
        await Assert.That(() => ((IAddChild)textBox).AddChild(new Button())).Throws<InvalidOperationException>();

        var document = new FlowDocument();
        var richTextBox = new RichTextBox();
        ((IAddChild)richTextBox).AddChild(document);
        await Assert.That(richTextBox.Document).IsSameReferenceAs(document);
        await Assert.That(() => ((IAddChild)richTextBox).AddText("text")).Throws<ArgumentException>();

        var viewer = new FlowDocumentScrollViewer();
        var viewerDocument = new FlowDocument();
        ((IAddChild)viewer).AddChild(viewerDocument);
        await Assert.That(viewer.Document).IsSameReferenceAs(viewerDocument);
        await Assert.That(() => ((IAddChild)viewer).AddChild(new FlowDocument())).Throws<ArgumentException>();

        var reader = new FlowDocumentReader();
        await Assert.That(() => ((IAddChild)reader).AddChild(new Button())).Throws<ArgumentException>();
    }

    /// <summary>Verifies items owners store, read and clear per-item values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemsOwnersStoreItemValues()
    {
        var item = new object();
        var other = new object();
        foreach (IContainItemStorage storage in new IContainItemStorage[] { new ListBox(), new GroupItem() })
        {
            await Assert.That(storage.ReadItemValue(item, FrameworkElement.TagProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            storage.StoreItemValue(item, FrameworkElement.TagProperty, "a");
            storage.StoreItemValue(item, FrameworkElement.WidthProperty, 1D);
            storage.StoreItemValue(other, FrameworkElement.TagProperty, "b");
            await Assert.That(storage.ReadItemValue(item, FrameworkElement.TagProperty)).IsEqualTo("a");

            storage.ClearItemValue(item, FrameworkElement.WidthProperty);
            await Assert.That(storage.ReadItemValue(item, FrameworkElement.WidthProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);

            storage.ClearValue(FrameworkElement.TagProperty);
            await Assert.That(storage.ReadItemValue(other, FrameworkElement.TagProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);

            storage.StoreItemValue(item, FrameworkElement.TagProperty, "c");
            storage.Clear();
            await Assert.That(storage.ReadItemValue(item, FrameworkElement.TagProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        }
    }

    /// <summary>Verifies grid definition collections can be assigned: as in WPF, a grid adopts a detached collection and detaches its previous one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GridDefinitionCollectionsAreSettable()
    {
        var source = new Grid();
        var column = new ColumnDefinition();
        var row = new RowDefinition();
        source.ColumnDefinitions.Add(column);
        source.RowDefinitions.Add(row);
        var columns = source.ColumnDefinitions;
        var rows = source.RowDefinitions;
        source.ColumnDefinitions = null!;
        source.RowDefinitions = null!;

        var target = new Grid();
        var previousColumns = target.ColumnDefinitions;
        previousColumns.Add(new());
        target.ColumnDefinitions = columns;
        target.RowDefinitions = rows;

        await Assert.That(target.ColumnDefinitions).IsSameReferenceAs(columns);
        await Assert.That(target.RowDefinitions).IsSameReferenceAs(rows);
        await Assert.That(target.ColumnDefinitions[0]).IsSameReferenceAs(column);
        await Assert.That(target.RowDefinitions[0]).IsSameReferenceAs(row);
        await Assert.That(((FrameworkContentElement)column).Parent).IsSameReferenceAs(target);
        await Assert.That(((FrameworkContentElement)previousColumns[0]).Parent).IsNull();
        await Assert.That(source.ColumnDefinitions.Count).IsEqualTo(0);
        await Assert.That(source.RowDefinitions.Count).IsEqualTo(0);
    }

    /// <summary>Verifies members that WPF declares public or with protected setters are reachable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PublicAndProtectedStateMembersAreReachable()
    {
        var thumb = new ProbeThumb();
        thumb.SetDragging(true);
        var menuItem = new ProbeMenuItem();
        menuItem.SetState(true);

        await Assert.That(thumb.IsDragging).IsTrue();
        await Assert.That(menuItem.IsPressed).IsTrue();
        await Assert.That(menuItem.IsHighlighted).IsTrue();
        await Assert.That(new ComboBox().IsSelectionBoxHighlighted).IsFalse();
        await Assert.That(new StackPanel().ShouldSerializeChildren()).IsFalse();
        await Assert.That(typeof(IQueryAmbient).IsAssignableFrom(typeof(Application))).IsTrue();
    }

    /// <summary>Verifies framework types carry the abstract, sealed and base declarations WPF uses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FrameworkTypeShapesMatchWpf()
    {
        await Assert.That(typeof(ButtonBase).IsAbstract).IsTrue();
        await Assert.That(typeof(TextBoxBase).IsAbstract).IsTrue();
        await Assert.That(typeof(TriggerBase).IsAbstract).IsTrue();
        await Assert.That(typeof(TriggerBase).BaseType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(typeof(ScrollContentPresenter).IsSealed).IsTrue();
        await Assert.That(typeof(ListItemCollection).IsSealed).IsFalse();
        await Assert.That(typeof(PasswordBoxAutomationPeer).BaseType).IsEqualTo(typeof(TextAutomationPeer));
    }

    /// <summary>Verifies a sealed style's triggers can be read from another thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SealedTriggersDetachFromTheirDispatcher()
    {
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        var style = new Style(typeof(Button));
        style.Triggers.Add(trigger);
        style.Seal();

        var property = await Task.Run(() => trigger.Property);
        await Assert.That(property).IsSameReferenceAs(UIElement.IsEnabledProperty);
        await Assert.That(trigger.Dispatcher).IsNull();
    }

    /// <summary>Verifies the password peer sets but never reveals the password, and range peers are constructible.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PasswordAndRangePeersExposeWpfPatterns()
    {
        var box = new PasswordBox();
        var peer = new PasswordBoxAutomationPeer(box);
        var provider = (IValueProvider)peer;
        provider.SetValue("secret");
        var range = new RangeBaseAutomationPeer(new Slider());

        await Assert.That(box.Password).IsEqualTo("secret");
        await Assert.That(provider.IsReadOnly).IsFalse();
        await Assert.That(provider.Value).IsEqualTo(string.Empty);
        await Assert.That(peer.GetPattern(PatternInterface.Value)).IsSameReferenceAs(peer);
        await Assert.That(range.GetPattern(PatternInterface.RangeValue)).IsSameReferenceAs(range);
    }

    /// <summary>Verifies the scroll viewer peer reports scroll state and rejects scrolling content that cannot scroll.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollPeersExposeScrollPatterns()
    {
        var peer = new ScrollViewerAutomationPeer(new ScrollViewer());
        var provider = (IScrollProvider)peer;
        var itemPeer = new TreeViewItemAutomationPeer(new TreeViewItem());
        ((IScrollItemProvider)itemPeer).ScrollIntoView();
        provider.Scroll(ScrollAmount.NoAmount, ScrollAmount.NoAmount);
        provider.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, ScrollPatternIdentifiers.NoScroll);

        await Assert.That(peer.GetPattern(PatternInterface.Scroll)).IsSameReferenceAs(peer);
        await Assert.That(itemPeer.GetPattern(PatternInterface.ScrollItem)).IsSameReferenceAs(itemPeer);
        await Assert.That(provider.HorizontallyScrollable).IsFalse();
        await Assert.That(provider.VerticallyScrollable).IsFalse();
        await Assert.That(provider.HorizontalScrollPercent).IsEqualTo(ScrollPatternIdentifiers.NoScroll);
        await Assert.That(provider.VerticalViewSize).IsEqualTo(FullViewSize);
        await Assert.That(() => provider.Scroll(ScrollAmount.SmallIncrement, ScrollAmount.NoAmount)).Throws<InvalidOperationException>();
        await Assert.That(() => provider.SetScrollPercent(ScrollPatternIdentifiers.NoScroll, 1)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies hierarchy containers keep the sizes and constraints a virtualizing panel gives them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HierarchyContainersKeepVirtualizationInfo()
    {
        var constraints = new HierarchicalVirtualizationConstraints(new(1), VirtualizationCacheLengthUnit.Page, new(0, 0, 1, 1));
        foreach (IHierarchicalVirtualizationAndScrollInfo info in new IHierarchicalVirtualizationAndScrollInfo[] { new TreeViewItem(), new GroupItem() })
        {
            info.Constraints = constraints;
            info.MustDisableVirtualization = true;
            info.InBackgroundLayout = true;

            await Assert.That(info.Constraints).IsEqualTo(constraints);
            await Assert.That(info.MustDisableVirtualization).IsTrue();
            await Assert.That(info.InBackgroundLayout).IsTrue();
            await Assert.That(info.ItemsHost).IsNotNull();
            await Assert.That(info.HeaderDesiredSizes.PixelSize).IsEqualTo(default(Size));
        }
    }

    /// <summary>Verifies the text service providers, the generator's weak event listener and the page viewer selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ServiceAndListenerInterfacesAreImplemented()
    {
        var list = new ListBox();
        var changes = 0;
        list.ItemContainerGenerator.ItemsChanged += (_, _) => changes++;
        var listener = (IWeakEventListener)list.ItemContainerGenerator;
        var change = new System.Collections.Specialized.NotifyCollectionChangedEventArgs(System.Collections.Specialized.NotifyCollectionChangedAction.Reset);
        var handled = listener.ReceiveWeakEvent(typeof(System.Collections.Specialized.CollectionChangedEventManager), list, change);
        var ignored = listener.ReceiveWeakEvent(typeof(object), list, change);
        var viewer = new FlowDocumentPageViewer();
        var emptySelection = viewer.Selection;
        viewer.Document = new FlowDocument();
        IEnumerable<ResourceDictionary> dictionaries = System.Windows.Diagnostics.ResourceDictionaryDiagnostics.GetResourceDictionariesForSource(new("a.xaml", UriKind.Relative));

        await Assert.That(handled).IsTrue();
        await Assert.That(ignored).IsFalse();
        await Assert.That(changes).IsEqualTo(1);
        await Assert.That(((IServiceProvider)new TextBlock()).GetService(typeof(object))).IsNull();
        await Assert.That(((IServiceProvider)new FlowDocumentScrollViewer()).GetService(typeof(object))).IsNull();
        await Assert.That(static () => ((IServiceProvider)new TextBlock()).GetService(null!)).Throws<ArgumentNullException>();
        await Assert.That(emptySelection).IsNull();
        await Assert.That(viewer.Selection).IsNotNull();
        await Assert.That(viewer.Selection).IsSameReferenceAs(viewer.Selection);
        await Assert.That(dictionaries.GetEnumerator().MoveNext()).IsFalse();
    }

    /// <summary>Exposes the protected dragging setter.</summary>
    private sealed class ProbeThumb : Thumb
    {
        /// <summary>Sets the dragging state.</summary>
        /// <param name="value">The state to set.</param>
        public void SetDragging(bool value) => IsDragging = value;
    }

    /// <summary>Exposes the protected menu item state setters.</summary>
    private sealed class ProbeMenuItem : MenuItem
    {
        /// <summary>Sets the pressed and highlighted states.</summary>
        /// <param name="value">The state to set.</param>
        public void SetState(bool value)
        {
            IsPressed = value;
            IsHighlighted = value;
        }
    }
}
