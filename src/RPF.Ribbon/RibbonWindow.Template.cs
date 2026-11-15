// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Globalization;
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the window, which WPF reads from its theme dictionary.</content>
public partial class RibbonWindow
{
    /// <summary>The name of the border around the client area border.</summary>
    private const string NonClientAreaBorderName = "NonClientAreaBorder";

    /// <summary>The name of the border with the highlight of the frame.</summary>
    private const string WindowHighlightBorderName = "WindowHighlightBorder";

    /// <summary>The name of the border with the shadow of the frame.</summary>
    private const string WindowShadowBorderName = "WindowShadowBorder";

    /// <summary>The name of the border that shows the active or the inactive frame color.</summary>
    private const string MiddleBorderName = "MiddleBorder";

    /// <summary>The name of the grid that holds the icon and the caption buttons.</summary>
    private const string ButtonPanelName = "ButtonPanel";

    /// <summary>The name of the presenter of the content of the window.</summary>
    private const string RootContentPresenterName = "PART_RootContentPresenter";

    /// <summary>The name of the grip that resizes the window.</summary>
    private const string WindowResizeGripName = "WindowResizeGrip";

    /// <summary>The name of the button that minimizes the window.</summary>
    private const string MinimizeButtonName = "PART_MinimizeWindowButton";

    /// <summary>The name of the button that restores the window.</summary>
    private const string RestoreButtonName = "PART_RestoreWindowButton";

    /// <summary>The name of the button that maximizes the window.</summary>
    private const string MaximizeButtonName = "PART_MaximizeWindowButton";

    /// <summary>The name of the button that closes the window.</summary>
    private const string CloseButtonName = "PART_CloseWindowButton";

    /// <summary>The path of a static property.</summary>
    private const string StaticPropertyPath = "(0)";

    /// <summary>The path of a property of the window chrome of the templated parent.</summary>
    private const string ChromePropertyPath = "(0).(1)";

    /// <summary>The name of the embedded resource that holds the icon of a window without an icon.</summary>
    private const string DefaultIconResourceName = "DefaultSystemIcon.png";

    /// <summary>The width of the buttons of the window under high contrast.</summary>
    private const double HighContrastButtonWidth = 18;

    /// <summary>The offset of the first stop of a caption gradient.</summary>
    private const double GradientStart = 0;

    /// <summary>The offset of the last stop of a caption gradient.</summary>
    private const double GradientEnd = 1;

    /// <summary>The thickness of the highlights of the frame.</summary>
    private static readonly Thickness LightEdgeThickness = new(1, 1, 0, 0);

    /// <summary>The thickness of the shadows of the frame.</summary>
    private static readonly Thickness DarkEdgeThickness = new(0, 0, 1, 1);

    /// <summary>The margin of the borders inside the frame.</summary>
    private static readonly Thickness FrameInset = new(1);

    /// <summary>The margin of the middle border.</summary>
    private static readonly Thickness MiddleInset = new(2);

    /// <summary>The margin of the icon.</summary>
    private static readonly Thickness IconMargin = new(3, 0, 0, 0);

    /// <summary>Guards the loading of the default icon.</summary>
    private static readonly Lock DefaultIconGate = new();

    /// <summary>The converter that gives the inactive caption gradient.</summary>
    private static readonly CaptionGradientConverter InactiveGradient = new(false);

    /// <summary>The icon of a window without an icon, or null before it was loaded.</summary>
    private static BitmapImage _defaultIcon;

    /// <summary>Creates a binding to the property of a static class, which the property follows when the class announces a change.</summary>
    /// <param name="property">The static property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateStaticBinding(PropertyInfo property) => new() { Path = new(StaticPropertyPath, property), Mode = BindingMode.OneWay };

    /// <summary>Creates a binding to a property of the window chrome of the window the template belongs to.</summary>
    /// <param name="property">The property of the chrome.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateChromeBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(ChromePropertyPath, WindowChrome.WindowChromeProperty, property), Mode = BindingMode.OneWay };

    /// <summary>Creates a binding that gives the icon of a window without an icon, which is loaded when the first window needs it.</summary>
    /// <returns>The binding.</returns>
    private static Binding CreateDefaultIconBinding()
    {
        var binding = TemplateTree.TemplatedParentBinding(IconProperty);
        binding.Converter = DefaultIconConverter.Instance;
        return binding;
    }

    /// <summary>Loads the icon of a window without an icon from the resources of the assembly, once.</summary>
    /// <returns>The frozen image, or null when the resource is missing or the host registered no image decoder.</returns>
    private static BitmapImage LoadDefaultIcon()
    {
        lock (DefaultIconGate)
        {
            if (_defaultIcon is not null)
            {
                return _defaultIcon;
            }

            using var stream = typeof(RibbonWindow).Assembly.GetManifestResourceStream(DefaultIconResourceName);
            if (stream is null)
            {
                return null;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            try
            {
                image.EndInit();
            }
            catch (InvalidOperationException)
            {
                // The rendering host registers the image decoder; without one the window has no default icon.
                return null;
            }

            image.Freeze();
            _defaultIcon = image;
            return image;
        }
    }

    /// <summary>Creates a frozen gradient from the gradient color to the caption color of the desktop.</summary>
    /// <param name="active">True for the colors of an active window.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateCaptionGradient(bool active)
    {
        var brush = new LinearGradientBrush { StartPoint = new(1, 0), EndPoint = new(0, 0) };
        brush.GradientStops.Add(new(active ? SystemColors.GradientActiveCaptionColor : SystemColors.GradientInactiveCaptionColor, GradientStart));
        brush.GradientStops.Add(new(active ? SystemColors.ActiveCaptionColor : SystemColors.InactiveCaptionColor, GradientEnd));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the default style: the chrome of the window, its colors and the classic template.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        // WPF keeps one chrome for each window (x:Shared is false); the chrome of RPF only records its values, so one frozen chrome serves all windows.
        var chrome = new WindowChrome();
        chrome.Freeze();
        var style = new Style(typeof(RibbonWindow));
        style.Setters.Add(new Setter(WindowChrome.WindowChromeProperty, chrome));
        style.Setters.Add(new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(BorderBrushProperty, null));
        style.Setters.Add(new Setter(BorderThicknessProperty, default(Thickness)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the classic template with the triggers for the state of the window and for high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonWindow)) { Factory = CreateTemplateTree };
        var triggers = template.Triggers;
        triggers.Add(TemplateTree.CreateTrigger(
            IsActiveProperty,
            false,
            new Setter(Panel.BackgroundProperty, CreateGradientBinding(InactiveGradient), ButtonPanelName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.InactiveBorderBrushKey), MiddleBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            WindowStateProperty,
            WindowState.Maximized,
            new Setter(VisibilityProperty, Visibility.Collapsed, MaximizeButtonName),
            new Setter(VisibilityProperty, Visibility.Visible, RestoreButtonName)));
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(WidthProperty, HighContrastButtonWidth, MinimizeButtonName),
            new Setter(WidthProperty, HighContrastButtonWidth, MaximizeButtonName),
            new Setter(WidthProperty, HighContrastButtonWidth, RestoreButtonName),
            new Setter(WidthProperty, HighContrastButtonWidth, CloseButtonName)));
        triggers.Add(TemplateTree.CreateTrigger(IconProperty, null, new Setter(Image.SourceProperty, CreateDefaultIconBinding(), IconTemplateName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(ResizeModeProperty, ResizeMode.CanResizeWithGrip), (WindowStateProperty, WindowState.Normal)],
            new Setter(VisibilityProperty, Visibility.Visible, WindowResizeGripName)));
        return template;
    }

    /// <summary>Creates a binding that gives a caption gradient of the current system colors whenever the activation of the window is evaluated.</summary>
    /// <param name="converter">The converter that creates the gradient.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateGradientBinding(CaptionGradientConverter converter)
    {
        var binding = TemplateTree.TemplatedParentBinding(IsActiveProperty);
        binding.Converter = converter;
        return binding;
    }

    /// <summary>Builds the tree of the default template: the frame, the caption with the icon and the buttons, and the content.</summary>
    /// <param name="owner">The window.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var root = new Grid();
        var names = TemplateTree.CreateNames(root);
        _ = root.Children.Add(CreateNonClientAreaBorder(owner, names));
        _ = root.Children.Add(CreateRim(LightEdgeThickness, SystemColors.ControlLightBrushKey));
        _ = root.Children.Add(CreateRim(DarkEdgeThickness, SystemColors.ControlDarkDarkBrushKey));
        _ = root.Children.Add(CreateEdge(names, WindowHighlightBorderName, LightEdgeThickness, FrameInset, SystemColors.ControlLightLightBrushKey));
        _ = root.Children.Add(CreateEdge(names, WindowShadowBorderName, DarkEdgeThickness, FrameInset, SystemColors.ControlDarkBrushKey));
        _ = root.Children.Add(CreateEdge(names, MiddleBorderName, new(1), MiddleInset, SystemColors.ActiveBorderBrushKey));
        _ = root.Children.Add(CreateButtonPanel(names));
        _ = root.Children.Add(CreateContentHost(names));
        return root;
    }

    /// <summary>Builds the border around the client area, whose thickness is the non-client frame of the desktop.</summary>
    /// <param name="owner">The window.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateNonClientAreaBorder(Control owner, NameScope names)
    {
        var border = TemplateTree.Named(names, NonClientAreaBorderName, new Border());
        _ = border.SetTemplateBinding(Border.BorderThicknessProperty, CreateStaticBinding(typeof(SystemParameters).GetProperty(nameof(SystemParameters.WindowNonClientFrameThickness))));
        border.SetTemplateResourceReference(Border.BorderBrushProperty, SystemColors.ControlBrushKey);
        var client = TemplateTree.Named(names, ClientAreaBorderTemplateName, new Border());
        TemplateTree.Bind(client, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(client, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(client, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        border.Child = client;
        return border;
    }

    /// <summary>Builds a border that draws one edge of the frame.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the border.</param>
    /// <param name="thickness">The thickness of the border.</param>
    /// <param name="margin">The margin of the border.</param>
    /// <param name="brushKey">The key of the system brush of the edge.</param>
    /// <returns>The border.</returns>
    private static Border CreateEdge(NameScope names, string name, Thickness thickness, Thickness margin, ResourceKey brushKey)
    {
        var border = TemplateTree.Named(names, name, new Border { BorderThickness = thickness, Margin = margin });
        border.SetTemplateResourceReference(Border.BorderBrushProperty, brushKey);
        return border;
    }

    /// <summary>Builds the border that holds the content of the window and the grip that resizes it.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateContentHost(NameScope names)
    {
        var border = new Border();
        _ = border.SetTemplateBinding(Border.BorderThicknessProperty, CreateChromeBinding(WindowChrome.ResizeBorderThicknessProperty));
        var grid = new Grid();
        var presenter = TemplateTree.Named(names, RootContentPresenterName, new ContentPresenter());
        _ = grid.Children.Add(new Documents.AdornerDecorator { Child = presenter });
        var grip = TemplateTree.Named(names, WindowResizeGripName, new ResizeGrip
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsTabStop = false,
        });
        WindowChrome.SetResizeGripDirection(grip, ResizeGripDirection.BottomRight);
        grip.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        _ = grid.Children.Add(grip);
        border.Child = grid;
        return border;
    }

    /// <summary>Builds an unnamed border that draws one edge of the outer rim of the frame.</summary>
    /// <param name="thickness">The thickness of the border.</param>
    /// <param name="brushKey">The key of the system brush of the edge.</param>
    /// <returns>The border.</returns>
    private static Border CreateRim(Thickness thickness, ResourceKey brushKey)
    {
        var border = new Border { BorderThickness = thickness };
        border.SetTemplateResourceReference(Border.BorderBrushProperty, brushKey);
        return border;
    }

    /// <summary>Gives the default icon in place of the missing icon of the window.</summary>
    private sealed class DefaultIconConverter : IValueConverter
    {
        /// <summary>Gets the only instance.</summary>
        internal static DefaultIconConverter Instance { get; } = new();

        /// <summary>Gives the default icon.</summary>
        /// <param name="value">The icon of the window, which is ignored.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The icon, or null when it cannot be loaded.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => LoadDefaultIcon();

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Creates the gradient of the caption from the colors of the desktop at the time the binding is evaluated.</summary>
    /// <param name="active">True for the colors of an active window.</param>
    private sealed class CaptionGradientConverter(bool active) : IValueConverter
    {
        /// <summary>Gives the gradient.</summary>
        /// <param name="value">The value of the source, which is ignored.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The gradient.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => CreateCaptionGradient(active);

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
