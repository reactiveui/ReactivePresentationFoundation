// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <summary>Describes a property binding.</summary>
public class Binding : BindingBase
{
    /// <summary>Identifies property-change notifications for an indexer.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2311", Justification = "WPF exposes IndexerName as a public constant.")]
    public const string IndexerName = "Item[]";

    /// <summary>Marks a transfer that leaves the receiving property unchanged.</summary>
    public static readonly object DoNothing = new();

    /// <summary>Identifies the routed event raised when a binding transfers a value to its target.</summary>
    public static readonly RoutedEvent TargetUpdatedEvent = EventManager.RegisterRoutedEvent(
        "TargetUpdated",
        RoutingStrategy.Bubble,
        typeof(EventHandler<DataTransferEventArgs>),
        typeof(Binding));

    /// <summary>Identifies the routed event raised when a binding transfers a value to its source.</summary>
    public static readonly RoutedEvent SourceUpdatedEvent = EventManager.RegisterRoutedEvent(
        "SourceUpdated",
        RoutingStrategy.Bubble,
        typeof(EventHandler<DataTransferEventArgs>),
        typeof(Binding));

    /// <summary>Identifies the attached XML namespace manager property.</summary>
    public static readonly DependencyProperty XmlNamespaceManagerProperty = DependencyProperty.RegisterAttached(
        "XmlNamespaceManager",
        typeof(System.Xml.XmlNamespaceManager),
        typeof(Binding),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Tracks selector presence independently of the selected source object's value.</summary>
    private SourceSelection _sourceSelection;

    /// <summary>Initializes a new instance of the <see cref="Binding"/> class.</summary>
    public Binding()
        : this(string.Empty)
    {
        HasExplicitPath = false;
    }

    /// <summary>Initializes a new instance of the <see cref="Binding"/> class.</summary>
    /// <param name="path">The source property path, or an empty string or dot to bind the source object itself.</param>
    public Binding(string path) => Path = new(path);

    /// <summary>Identifies the source selector established by the public setters.</summary>
    private enum SourceSelection
    {
        /// <summary>No source selector has been assigned.</summary>
        None,

        /// <summary>An explicit object, including null, supplies the source.</summary>
        Source,

        /// <summary>A relative reference supplies the source.</summary>
        RelativeSource,

        /// <summary>A name reference supplies the source.</summary>
        ElementName,

        /// <summary>A cleared reference retains WPF's internal-source state.</summary>
        InternalSource,
    }

    /// <summary>Gets or sets the source property path. An empty path or dot selects the source object itself.</summary>
    public PropertyPath Path
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            HasExplicitPath = true;
        }
    }

    /// <summary>Gets or sets the relative source.</summary>
    [DefaultValue(null)]
    public RelativeSource? RelativeSource
    {
        get;
        set
        {
            CheckSealed();
            CheckSourceSelection(SourceSelection.RelativeSource);
            field = value;
            _sourceSelection = value is null ? SourceSelection.InternalSource : SourceSelection.RelativeSource;
        }
    }

    /// <summary>Gets or sets the source.</summary>
    public object? Source
    {
        get;
        set
        {
            CheckSealed();
            CheckSourceSelection(SourceSelection.Source);
            HasExplicitSource = !ReferenceEquals(value, DependencyProperty.UnsetValue);
            field = HasExplicitSource ? value : null;
            _sourceSelection = HasExplicitSource ? SourceSelection.Source : SourceSelection.InternalSource;
        }
    }

    /// <summary>Gets or sets whether a CollectionViewSource is used directly instead of its view.</summary>
    [DefaultValue(false)]
    public bool BindsDirectlyToSource
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the source name resolved in the target's nearest name scope.</summary>
    [DefaultValue(null)]
    public string? ElementName
    {
        get;
        set
        {
            CheckSealed();
            CheckSourceSelection(SourceSelection.ElementName);
            field = value;
            _sourceSelection = value is null ? SourceSelection.InternalSource : SourceSelection.ElementName;
        }
    }

    /// <summary>Gets or sets the synchronization direction.</summary>
    [DefaultValue(BindingMode.Default)]
    public BindingMode Mode
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    } = BindingMode.Default;

    /// <summary>Gets or sets when edits update the source.</summary>
    [DefaultValue(UpdateSourceTrigger.Default)]
    public UpdateSourceTrigger UpdateSourceTrigger
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the value converter.</summary>
    [DefaultValue(null)]
    public IValueConverter? Converter
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter parameter.</summary>
    [DefaultValue(null)]
    public object? ConverterParameter
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter culture.</summary>
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    [DefaultValue(null)]
    public Globalization.CultureInfo? ConverterCulture
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets the ordered custom validation rules for source transfers.</summary>
    public Collection<ValidationRule> ValidationRules { get; } = new NonNullValidationRuleCollection();

    /// <summary>Gets or sets whether source-update exceptions become validation errors.</summary>
    [DefaultValue(false)]
    public bool ValidatesOnExceptions
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether <see cref="IDataErrorInfo"/> is queried after a source update.</summary>
    [DefaultValue(false)]
    public bool ValidatesOnDataErrors
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether <see cref="INotifyDataErrorInfo"/> is queried and observed.</summary>
    [DefaultValue(true)]
    public bool ValidatesOnNotifyDataErrors
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    } = true;

    /// <summary>Gets or sets whether validation changes raise the bubbling Validation.Error event.</summary>
    [DefaultValue(false)]
    public bool NotifyOnValidationError
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets an application callback that converts source-update exceptions into error content.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UpdateSourceExceptionFilterCallback? UpdateSourceExceptionFilter { get; set; }

    /// <summary>Gets or sets whether TargetUpdated is raised when a value is transferred to the target.</summary>
    [DefaultValue(false)]
    public bool NotifyOnTargetUpdated
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether SourceUpdated is raised when a value is transferred to the source.</summary>
    [DefaultValue(false)]
    public bool NotifyOnSourceUpdated
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets whether the source is read on a background thread.</summary>
    [DefaultValue(false)]
    public bool IsAsync
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the value used by an asynchronous data source.</summary>
    [DefaultValue(null)]
    public object? AsyncState
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the XPath query used against an XML source.</summary>
    [DefaultValue(null)]
    public string? XPath
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets whether the caller supplied a CLR path instead of requesting XPath's implicit text path.</summary>
    internal bool HasExplicitPath { get; private set; }

    /// <summary>Gets whether Source was assigned, including an explicit null source.</summary>
    internal bool HasExplicitSource { get; private set; }

    /// <summary>Adds a handler for the SourceUpdated attached event.</summary>
    /// <param name="element">The element to attach the handler to.</param>
    /// <param name="handler">The handler.</param>
    public static void AddSourceUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler) =>
        AddTransferHandler(element, SourceUpdatedEvent, handler);

    /// <summary>Removes a handler for the SourceUpdated attached event.</summary>
    /// <param name="element">The element to detach the handler from.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveSourceUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler) =>
        RemoveTransferHandler(element, SourceUpdatedEvent, handler);

    /// <summary>Adds a handler for the TargetUpdated attached event.</summary>
    /// <param name="element">The element to attach the handler to.</param>
    /// <param name="handler">The handler.</param>
    public static void AddTargetUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler) =>
        AddTransferHandler(element, TargetUpdatedEvent, handler);

    /// <summary>Removes a handler for the TargetUpdated attached event.</summary>
    /// <param name="element">The element to detach the handler from.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveTargetUpdatedHandler(DependencyObject element, EventHandler<DataTransferEventArgs> handler) =>
        RemoveTransferHandler(element, TargetUpdatedEvent, handler);

    /// <summary>Gets the XML namespace manager for an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>The namespace manager.</returns>
    public static System.Xml.XmlNamespaceManager? GetXmlNamespaceManager(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (System.Xml.XmlNamespaceManager?)target.GetValue(XmlNamespaceManagerProperty);
    }

    /// <summary>Sets the XML namespace manager for an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="value">The namespace manager.</param>
    public static void SetXmlNamespaceManager(DependencyObject target, System.Xml.XmlNamespaceManager? value)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(XmlNamespaceManagerProperty, value);
    }

    /// <summary>Reports whether Path participates in serialization.</summary>
    /// <returns>Whether Path is set to a non-empty value.</returns>
    public bool ShouldSerializePath() => !string.IsNullOrEmpty(Path.Path);

    /// <summary>Reports whether Source participates in serialization.</summary>
    /// <returns>Whether an explicit source object is set.</returns>
    public bool ShouldSerializeSource() => Source is not null;

    /// <summary>Reports whether one or more validation rules participate in serialization.</summary>
    /// <returns>Whether the rule collection is nonempty.</returns>
    public bool ShouldSerializeValidationRules() => ValidationRules.Count != 0;

    /// <summary>Raises a SourceUpdated or TargetUpdated event on the binding target when notification is enabled.</summary>
    /// <param name="definition">The binding definition.</param>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target property.</param>
    /// <param name="source">Whether the source was updated; otherwise the target.</param>
    internal static void NotifyDataTransfer(BindingBase definition, DependencyObject target, DependencyProperty? property, bool source)
    {
        var (onSource, onTarget) = definition switch
        {
            Binding binding => (binding.NotifyOnSourceUpdated, binding.NotifyOnTargetUpdated),
            MultiBinding multiBinding => (multiBinding.NotifyOnSourceUpdated, multiBinding.NotifyOnTargetUpdated),
            _ => (false, false),
        };
        if (!(source ? onSource : onTarget) || property is null)
        {
            return;
        }

        DataTransferEventArgs args = new(target, property) { RoutedEvent = source ? SourceUpdatedEvent : TargetUpdatedEvent };
        if (target is UIElement element)
        {
            element.RaiseEvent(args);
        }
        else if (target is ContentElement content)
        {
            content.RaiseEvent(args);
        }
        else if (target is UIElement3D element3D)
        {
            element3D.RaiseEvent(args);
        }
    }

    /// <inheritdoc/>
    internal override bool TryGetSetterTransfer(out BindingMode mode, out UpdateSourceTrigger trigger)
    {
        mode = Mode;
        trigger = UpdateSourceTrigger;
        return true;
    }

    /// <inheritdoc/>
    internal override BindingExpression CreateExpression(FrameworkElement target, DependencyProperty property, bool template)
    {
        SealDefinition();
        return new(target, property, this, template);
    }

    /// <summary>Adds a routed handler to a supported element type.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler.</param>
    private static void AddTransferHandler(DependencyObject element, RoutedEvent routedEvent, EventHandler<DataTransferEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        if (element is UIElement uiElement)
        {
            uiElement.AddHandler(routedEvent, handler);
        }
        else if (element is ContentElement content)
        {
            content.AddHandler(routedEvent, handler);
        }
        else if (element is UIElement3D element3D)
        {
            element3D.AddHandler(routedEvent, handler);
        }
        else
        {
            throw new ArgumentException("The element must be a UIElement, ContentElement or UIElement3D.", nameof(element));
        }
    }

    /// <summary>Removes a routed handler from a supported element type.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler.</param>
    private static void RemoveTransferHandler(DependencyObject element, RoutedEvent routedEvent, EventHandler<DataTransferEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        if (element is UIElement uiElement)
        {
            uiElement.RemoveHandler(routedEvent, handler);
        }
        else if (element is ContentElement content)
        {
            content.RemoveHandler(routedEvent, handler);
        }
        else if (element is UIElement3D element3D)
        {
            element3D.RemoveHandler(routedEvent, handler);
        }
        else
        {
            throw new ArgumentException("The element must be a UIElement, ContentElement or UIElement3D.", nameof(element));
        }
    }

    /// <summary>Rejects mutually exclusive source selectors before changing the definition.</summary>
    /// <param name="selection">The selector being assigned.</param>
    private void CheckSourceSelection(SourceSelection selection)
    {
        if (_sourceSelection == SourceSelection.None || _sourceSelection == selection)
        {
            return;
        }

        throw new InvalidOperationException($"Binding.{selection} cannot be set while using Binding.{_sourceSelection}.");
    }

    /// <summary>Preserves WPF's eager null rejection while exposing the public collection contract.</summary>
    private sealed class NonNullValidationRuleCollection : Collection<ValidationRule>
    {
        /// <inheritdoc/>
        protected override void InsertItem(int index, ValidationRule item)
        {
            ArgumentNullException.ThrowIfNull(item);
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, ValidationRule item)
        {
            ArgumentNullException.ThrowIfNull(item);
            base.SetItem(index, item);
        }
    }
}
