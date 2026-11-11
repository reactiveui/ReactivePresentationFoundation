// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups inline content with a navigation destination.</summary>
[TextElementEditingBehavior(IsMergeable = false, IsTypographicOnly = false)]
public partial class Hyperlink : Span
{
    /// <summary>Identifies the bubbling navigation request event.</summary>
#nullable disable annotations
    public static readonly RoutedEvent RequestNavigateEvent = EventManager.RegisterRoutedEvent(nameof(RequestNavigate), RoutingStrategy.Bubble, typeof(RequestNavigateEventHandler), typeof(Hyperlink));
#nullable restore annotations

    /// <summary>Identifies the navigation destination.</summary>
    public static readonly DependencyProperty NavigateUriProperty = DependencyProperty.Register(nameof(NavigateUri), typeof(Uri), typeof(Hyperlink));

    /// <summary>Identifies the navigation target name.</summary>
    public static readonly DependencyProperty TargetNameProperty = DependencyProperty.Register(nameof(TargetName), typeof(string), typeof(Hyperlink), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>The enabled default theme foreground.</summary>
    private static readonly SolidColorBrush DefaultForeground = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(0, 102, 204));

    /// <summary>The disabled default theme foreground.</summary>
    private static readonly SolidColorBrush DisabledForeground = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(109, 109, 109));

    /// <summary>The default theme underline.</summary>
    private static readonly TextDecorationCollection DefaultDecorations = System.Windows.TextDecorations.Underline;

    /// <summary>Initializes a new instance of the <see cref = "Hyperlink"/> class.</summary>
    public Hyperlink()
    {
    }

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref = "Hyperlink"/> class.</summary>
    /// <param name = "childInline">The child inline, or null for an empty hyperlink.</param>
    public Hyperlink(Inline childInline)
        : base(childInline)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Hyperlink"/> class at a document position.</summary>
    /// <param name="childInline">The child inline, or null for an empty hyperlink.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    public Hyperlink(Inline childInline, TextPointer insertionPosition)
        : base(childInline, insertionPosition)
    {
    }
#nullable restore annotations

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Hyperlink"/> class around existing inline content.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The last position of the range.</param>
    public Hyperlink(TextPointer start, TextPointer end) => InitializeRange(start, end);
#nullable restore annotations

    /// <summary>Occurs when navigation is requested.</summary>
#nullable disable annotations
    [SuppressMessage("Design", "RCS1159", Justification = "RequestNavigateEventHandler is the canonical WPF event type.")]
    [SuppressMessage("Design", "SST2304", Justification = "RequestNavigateEventHandler is the canonical WPF event type.")]
    public event RequestNavigateEventHandler RequestNavigate
    {
        add => AddHandler(RequestNavigateEvent, value);
        remove => RemoveHandler(RequestNavigateEvent, value);
    }
#nullable restore annotations

    /// <summary>Gets or sets the destination.</summary>
    public Uri? NavigateUri { get => (Uri?)GetValue(NavigateUriProperty); set => SetValue(NavigateUriProperty, value); }

    /// <summary>Gets or sets the navigation target name.</summary>
#nullable disable annotations
    [Bindable(true)]
    [CustomCategory("Navigation")]
    [Localizability(LocalizationCategory.None, Modifiability = Modifiability.Unmodifiable)]
    public string TargetName { get => (string)GetValue(TargetNameProperty); set => SetValue(TargetNameProperty, value); }
#nullable restore annotations

    /// <summary>Requests navigation through the application's handler.</summary>
    public void DoClick()
    {
        if (NavigateUri is not { } uri)
        {
            return;
        }

        var args = new RequestNavigateEventArgs(uri, TargetName);
        RaiseEvent(args);
        if (args.Handled)
        {
            return;
        }

        _ = Navigation.NavigationService.GetNavigationService(this)?.Navigate(uri);
    }

    /// <summary>Copies navigation metadata and subscriptions to an editor snapshot.</summary>
    /// <param name = "target">The snapshot hyperlink.</param>
    internal void CopyNavigationTo(Hyperlink target)
    {
        target.NavigateUri = NavigateUri;
        if (TargetName is not { Length: 0 } || ReadLocalValue(TargetNameProperty) != DependencyProperty.UnsetValue)
        {
            target.TargetName = TargetName;
        }

        CopyInstanceHandlersTo(RequestNavigateEvent, target);
    }

    /// <inheritdoc/>
    protected override void RefreshOwnPresentation() => CoerceValue(ForegroundProperty);

    /// <inheritdoc/>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The default theme setter value.</param>
    /// <returns>Whether the hyperlink theme supplies this property.</returns>
    protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
    {
        if (ReferenceEquals(dependencyProperty, ForegroundProperty))
        {
            value = RootDocument?.DocumentInteractionEnabled is false ? DisabledForeground : DefaultForeground;
            return true;
        }

        if (ReferenceEquals(dependencyProperty, TextDecorationsProperty))
        {
            value = DefaultDecorations;
            return true;
        }

        return base.TryGetDefaultStyleValue(dependencyProperty, out value);
    }
}
