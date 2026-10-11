// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;

namespace System.Windows.Controls;

/// <summary>Hosts content that can be navigated to inside a <see cref="Frame"/> or <see cref="NavigationWindow"/>.</summary>
[Markup.ContentProperty(nameof(Content))]
public class Page : FrameworkElement, Markup.IAddChild
{
    /// <summary>Identifies the <see cref="Background"/> dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(Page),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnBackgroundChanged));

    /// <summary>Identifies the <see cref="Content"/> dependency property.</summary>
    public static readonly DependencyProperty ContentProperty = ContentControl.ContentProperty.AddOwner(
        typeof(Page),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnContentChanged));

    /// <summary>Identifies the <see cref="FontFamily"/> dependency property.</summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(Page));

    /// <summary>Identifies the <see cref="FontSize"/> dependency property.</summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(Page));

    /// <summary>Identifies the <see cref="Foreground"/> dependency property.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(Page));

    /// <summary>Identifies the <see cref="KeepAlive"/> dependency property.</summary>
    public static readonly DependencyProperty KeepAliveProperty = JournalEntry.KeepAliveProperty.AddOwner(typeof(Page));

    /// <summary>Identifies the <see cref="Template"/> dependency property.</summary>
    public static readonly DependencyProperty TemplateProperty = Control.TemplateProperty.AddOwner(
        typeof(Page),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnTemplateChanged));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(Page),
        new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Hosts the content as the page's only visual and logical child; it applies the template of the page.</summary>
    private readonly PageTemplateHost _presenter = new();

    /// <summary>Stores window settings requested before the page is hosted.</summary>
    private readonly PageWindowSettings _window = new();

    /// <summary>Initializes static members of the <see cref="Page"/> class: its default style key.</summary>
    static Page() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Page), new FrameworkPropertyMetadata(typeof(Page)));

    /// <summary>Initializes a new instance of the <see cref="Page"/> class.</summary>
    public Page()
    {
        AddVisualChild(_presenter);
        AddLogicalChild(_presenter);
    }

    /// <summary>Gets or sets the brush that paints the page background.</summary>
    [Category("Appearance")]
    public Brush? Background
    {
        get => (Brush?)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the page content.</summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Gets or sets the font family.</summary>
    [Bindable(true)]
    [Category("Appearance")]
    [Localizability(LocalizationCategory.Font, Modifiability = Modifiability.Unmodifiable)]
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty)!;
        set => SetValue(FontFamilyProperty, value);
    }

    /// <summary>Gets or sets the font size.</summary>
    [Bindable(true)]
    [Category("Appearance")]
    [TypeConverter(typeof(FontSizeConverter))]
    [Localizability(LocalizationCategory.None)]
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty)!;
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>Gets or sets the foreground brush.</summary>
    [Bindable(true)]
    [Category("Appearance")]
    public Brush? Foreground
    {
        get => (Brush?)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the page is kept alive in the journal.</summary>
    public bool KeepAlive
    {
        get => (bool)GetValue(KeepAliveProperty)!;
        set => SetValue(KeepAliveProperty, value);
    }

    /// <summary>Gets the navigation service that hosts the page.</summary>
    public NavigationService? NavigationService => NavigationService.GetNavigationService(this);

    /// <summary>Gets or sets a value indicating whether the host window shows its navigation UI.</summary>
    public bool ShowsNavigationUI
    {
        get
        {
            VerifyAccess();
            return HostWindow is NavigationWindow window
                ? window.ShowsNavigationUI
                : _window.ShowsNavigationUI ?? throw new InvalidOperationException("Cannot query window properties when the page is not in a tree with a window.");
        }

        set
        {
            VerifyAccess();
            _window.ShowsNavigationUI = value;
            ApplyWindowSettings();
        }
    }

    /// <summary>Gets or sets the page template.</summary>
    public ControlTemplate? Template
    {
        get => (ControlTemplate?)GetValue(TemplateProperty);
        set => SetValue(TemplateProperty, value);
    }

    /// <summary>Gets or sets the page title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty)!;
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the height of the host window.</summary>
    public double WindowHeight
    {
        get
        {
            VerifyAccess();
            return HostWindow?.Height ?? _window.Height;
        }

        set
        {
            VerifyAccess();
            _window.Height = value;
            ApplyWindowSettings();
        }
    }

    /// <summary>Gets or sets the title of the host window.</summary>
    [Localizability(LocalizationCategory.Title)]
    public string WindowTitle
    {
        get
        {
            VerifyAccess();
            return HostWindow?.Title ?? _window.Title ?? string.Empty;
        }

        set
        {
            VerifyAccess();
            _window.Title = value;
            ApplyWindowSettings();
        }
    }

    /// <summary>Gets or sets the width of the host window.</summary>
    public double WindowWidth
    {
        get
        {
            VerifyAccess();
            return HostWindow?.Width ?? _window.Width;
        }

        set
        {
            VerifyAccess();
            _window.Width = value;
            ApplyWindowSettings();
        }
    }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            return new[] { _presenter }.GetEnumerator();
        }
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => 1;

    /// <summary>Gets the window that hosts the page, when the page is presented at the top of a window.</summary>
    private Window? HostWindow
    {
        get
        {
            for (var current = NavigationService.GetParent(this); current is not null; current = NavigationService.GetParent(current))
            {
                if (current is Window window)
                {
                    return window;
                }
            }

            return null;
        }
    }

    /// <summary>Gets whether <see cref="ShowsNavigationUI"/> was set.</summary>
    /// <returns><see langword="true"/> when the value was set.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeShowsNavigationUI() => _window.ShowsNavigationUI is not null;

    /// <summary>Gets whether <see cref="Title"/> should be serialized.</summary>
    /// <returns><see langword="true"/> when the title is not empty.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeTitle() => !string.IsNullOrEmpty(Title);

    /// <summary>Gets whether <see cref="WindowHeight"/> was set.</summary>
    /// <returns><see langword="true"/> when the value was set.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeWindowHeight() => !double.IsNaN(_window.Height);

    /// <summary>Gets whether <see cref="WindowTitle"/> was set.</summary>
    /// <returns><see langword="true"/> when the value was set.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeWindowTitle() => _window.Title is not null;

    /// <summary>Gets whether <see cref="WindowWidth"/> was set.</summary>
    /// <returns><see langword="true"/> when the value was set.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeWindowWidth() => !double.IsNaN(_window.Width);

    /// <inheritdoc/>
#nullable disable annotations
    protected internal sealed override void OnVisualParentChanged(DependencyObject oldParent)
#nullable restore annotations
    {
        base.OnVisualParentChanged(oldParent);
        ApplyWindowSettings();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _presenter.Measure(availableSize);
        return _presenter.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _presenter.Arrange(new(default, finalSize));
        return finalSize;
    }

    /// <inheritdoc/>
#nullable disable annotations
    protected override Visual GetVisualChild(int index) =>
        index == 0 ? _presenter : throw new ArgumentOutOfRangeException(nameof(index));
#nullable restore annotations

    /// <summary>Called when <see cref="Template"/> changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected virtual void OnTemplateChanged(ControlTemplate? oldTemplate, ControlTemplate? newTemplate)
    {
    }

    /// <summary>Adds the single content object.</summary>
    /// <param name="value">The content.</param>
    void Markup.IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Content is not null)
        {
            throw new InvalidOperationException("Page can contain only one content object.");
        }

        Content = value;
    }

    /// <summary>Accepts insignificant markup whitespace.</summary>
    /// <param name="text">The text node.</param>
    void Markup.IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("Page cannot contain text.", nameof(text));
    }

    /// <summary>Hosts new content.</summary>
    /// <param name="d">The page.</param>
    /// <param name="e">The change.</param>
    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((Page)d)._presenter.Content = e.NewValue;

    /// <summary>Raises the template changed callback.</summary>
    /// <param name="d">The page.</param>
    /// <param name="e">The change.</param>
    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var page = (Page)d;
        page._presenter.ApplyPageTemplate(e.NewValue as ControlTemplate);
        page.OnTemplateChanged((ControlTemplate?)e.OldValue, (ControlTemplate?)e.NewValue);
    }

    /// <summary>Gives the host of the template the background, which the template binds.</summary>
    /// <param name="d">The page.</param>
    /// <param name="e">The change.</param>
    private static void OnBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((Page)d)._presenter.SetValue(BackgroundProperty, e.NewValue);

    /// <summary>Pushes window settings requested by the page to the window that hosts it.</summary>
    private void ApplyWindowSettings()
    {
        if (HostWindow is not { } window)
        {
            return;
        }

        if (_window.Title is not null)
        {
            window.Title = _window.Title;
        }

        if (!double.IsNaN(_window.Width))
        {
            window.Width = _window.Width;
        }

        if (!double.IsNaN(_window.Height))
        {
            window.Height = _window.Height;
        }

        if (_window.ShowsNavigationUI is not { } shows || window is not NavigationWindow navigationWindow)
        {
            return;
        }

        navigationWindow.ShowsNavigationUI = shows;
    }

    /// <summary>Stores window settings requested before the page is hosted.</summary>
    private sealed class PageWindowSettings
    {
        /// <summary>Gets or sets the requested title.</summary>
        internal string? Title { get; set; }

        /// <summary>Gets or sets the requested width.</summary>
        internal double Width { get; set; } = double.NaN;

        /// <summary>Gets or sets the requested height.</summary>
        internal double Height { get; set; } = double.NaN;

        /// <summary>Gets or sets the requested navigation UI visibility.</summary>
        internal bool? ShowsNavigationUI { get; set; }
    }
}
