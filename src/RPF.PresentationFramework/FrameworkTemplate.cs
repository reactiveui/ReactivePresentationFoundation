// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Defines reusable visual content and the resources used to construct its instances.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares this extensible template base abstract without abstract members.")]
[ContentProperty("VisualTree")]
[Localizability(LocalizationCategory.NeverLocalize)]
public abstract class FrameworkTemplate : DispatcherObject, INameScope, IQueryAmbient
{
    /// <summary>The diagnostic for assigning deferred content twice.</summary>
    private const string ContentSetTwiceMessage = "Template's TemplateContent property can only be set once.";

    /// <summary>The diagnostic for an unrelated instance namescope.</summary>
    private const string InvalidInstanceMessage = "This operation is valid only on elements that have this template applied.";

    /// <summary>The diagnostic for a sealed definition mutation.</summary>
    private const string SealedMessage = "After a 'Template' is in use (sealed), it cannot be modified.";

    /// <summary>The diagnostic for a content-element visual root.</summary>
    private static readonly CompositeFormat InvalidVisualRootMessage = CompositeFormat.Parse(
        "'{0}' Style TargetType is a FrameworkElement, but the VisualTree root element '{1}' is a FrameworkContentElement. " +
        "The root of the VisualTree must be a FrameworkElement when the TargetType is FrameworkElement.");

    /// <summary>The definition names, independent of every instantiated tree.</summary>
    private readonly NameScope _nameScope = new();

    /// <summary>The visual factory definition.</summary>
    private FrameworkElementFactory _visualTree;

    /// <summary>The deferred XAML definition.</summary>
    private TemplateContent _template;

    /// <summary>The lazily created definition resources.</summary>
    private ResourceDictionary _resources;

    /// <summary>Whether deferred content has been assigned.</summary>
    private bool _hasContent;

    /// <summary>Whether definitions reject further changes.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="FrameworkTemplate"/> class.</summary>
    protected FrameworkTemplate()
    {
    }

    /// <summary>Gets whether deferred XAML content has been assigned.</summary>
    public bool HasContent
    {
        get
        {
            VerifyAccess();
            return _hasContent;
        }
    }

    /// <summary>Gets whether this template has been sealed.</summary>
    public bool IsSealed
    {
        get
        {
            VerifyAccess();
            return _sealed;
        }
    }

    /// <summary>Gets or sets the resources available to template instances.</summary>
    [Ambient]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ResourceDictionary Resources
    {
        get
        {
            VerifyAccess();
            _resources ??= new();
            if (_sealed)
            {
                _resources.IsReadOnly = true;
            }

            return _resources;
        }

        set
        {
            VerifyAccess();
            CheckSealed();
            _resources = value;
        }
    }

    /// <summary>Gets or sets the retained deferred XAML content.</summary>
    [Ambient]
    [DefaultValue(null)]
    [SuppressMessage("Reliability", "SST2409", Justification = "WPF Template assignment throws NullReferenceException for null deferred content.")]
    [SuppressMessage("Design", "CA2201", Justification = "WPF Template assignment throws NullReferenceException for null deferred content.")]
    public TemplateContent Template
    {
        get => _template;
        set
        {
            CheckSealed();
            if (_hasContent)
            {
                throw new XamlParseException(ContentSetTwiceMessage);
            }

            if (value is null)
            {
                throw new NullReferenceException();
            }

            value.OwnerTemplate = this;
            value.ParseXaml();
            _template = value;
            _hasContent = true;
            ContentVersion++;
        }
    }

    /// <summary>Gets or sets the factory tree used to construct instances.</summary>
    public FrameworkElementFactory VisualTree
    {
        get
        {
            VerifyAccess();
            return _visualTree;
        }
        set
        {
            VerifyAccess();
            CheckSealed();
            if (value?.Type is { } type && typeof(FrameworkContentElement).IsAssignableFrom(type))
            {
                throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, InvalidVisualRootMessage, nameof(FrameworkElement), type.Name));
            }

            _visualTree = value;
            ContentVersion++;
        }
    }

    /// <summary>Gets the effective target type used by template property conversion.</summary>
    internal virtual Type TargetTypeInternal => null;

    /// <summary>Gets or sets the portable factory used when no canonical content representation exists.</summary>
    internal Func<DependencyObject> StandaloneFactory { get; set; }

    /// <summary>Gets the revision used to reject construction made obsolete by definition changes.</summary>
    internal ulong ContentVersion { get; private protected set; }

    /// <summary>Gets the triggers sealed with this definition.</summary>
#nullable enable annotations
    internal virtual TriggerCollection? TriggersInternal => null;
#nullable disable annotations

    /// <summary>Finds an instantiated name on the element using this template.</summary>
    /// <param name="name">The instance name.</param>
    /// <param name="templatedParent">The element using the template.</param>
    /// <returns>The named instance, or null.</returns>
    public object FindName(string name, FrameworkElement templatedParent)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(templatedParent);
        if (TryFindDataTemplateName(name, templatedParent, out var result))
        {
            return result;
        }

        if (templatedParent is not Control control || !ReferenceEquals(control.Template, this))
        {
            throw new InvalidOperationException(InvalidInstanceMessage);
        }

        return control.FindTemplateName(name);
    }

    /// <summary>Constructs an independent visual tree.</summary>
    /// <returns>The constructed root, or null when the definition is empty.</returns>
    public DependencyObject LoadContent()
    {
        if (_template is not null)
        {
            Seal();
        }

        return LoadContent(null);
    }

    /// <summary>Registers a name in the template definition scope.</summary>
    /// <param name="name">The definition name.</param>
    /// <param name="scopedElement">The definition object.</param>
    public void RegisterName(string name, object scopedElement)
    {
        VerifyAccess();
        _nameScope.RegisterName(name, scopedElement);
    }

    /// <summary>Seals the visual tree, triggers and resource graph.</summary>
    public void Seal()
    {
        VerifyAccess();
        if (_sealed)
        {
            return;
        }

        _visualTree?.Seal();
        if (TriggersInternal is { } triggers)
        {
            new StyleSealContext().Visit(triggers);
        }

        if (_resources is not null)
        {
            _resources.IsReadOnly = true;
        }

        _sealed = true;
        DetachFromDispatcher();
    }

    /// <summary>Determines whether resources should be serialized by the designer.</summary>
    /// <param name="manager">The active designer serialization manager.</param>
    /// <returns>Whether the manager has no XML writer.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeResources(XamlDesignerSerializationManager manager)
    {
        VerifyAccess();
        return manager?.XmlWriter is null;
    }

    /// <summary>Determines whether visual content should be serialized.</summary>
    /// <returns>Whether either visual definition is present.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeVisualTree()
    {
        VerifyAccess();
        return HasContent || VisualTree is not null;
    }

    /// <summary>Removes a name from the template definition scope.</summary>
    /// <param name="name">The definition name.</param>
    public void UnregisterName(string name)
    {
        VerifyAccess();
        _nameScope.UnregisterName(name);
    }

    /// <summary>Constructs a tree with optional per-node initialization for its owner.</summary>
    /// <param name="initialize">The initialization applied to each factory node.</param>
    /// <returns>The constructed root, or null when the definition is empty.</returns>
    internal DependencyObject LoadContent(Action<DependencyObject> initialize)
    {
        VerifyAccess();
        if (_visualTree is not null)
        {
            return _visualTree.CreateInstance(new NameScope(), initialize);
        }

        return _template is not null ? _template.LoadOwnedContent(initialize) : StandaloneFactory?.Invoke();
    }

    /// <summary>Rejects changes to sealed definitions.</summary>
    internal void CheckSealed()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException(SealedMessage);
    }

    /// <summary>Looks up an existing template resource without allocating a dictionary.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <param name="value">The resolved value.</param>
    /// <param name="canCache">Whether the result permits caching.</param>
    /// <returns>Whether the resource exists.</returns>
    internal bool TryFindResource(object resourceKey, out object value, out bool canCache)
    {
        canCache = true;
        value = null;
        return _resources?.TryGetValue(resourceKey, out value, out canCache) == true;
    }

    /// <summary>Captures only existing definition resources for live resource invalidation.</summary>
    /// <param name="scopes">The ordered resource scopes.</param>
    internal void CaptureResourceScopes(List<ResourceDictionary> scopes)
    {
        if (_resources is null)
        {
            return;
        }

        scopes.Add(_resources);
    }

    /// <summary>Resolves names associated with a specialized data presentation.</summary>
    /// <param name="name">The requested instance name.</param>
    /// <param name="templatedParent">The content owner.</param>
    /// <param name="result">The resolved instance.</param>
    /// <returns>Whether the specialized presentation owns this definition.</returns>
    internal virtual bool TryFindDataTemplateName(string name, FrameworkElement templatedParent, out object result)
    {
        result = null;
        return false;
    }

    /// <summary>Validates the element receiving a template instance.</summary>
    /// <param name="templatedParent">The receiving element.</param>
    protected virtual void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
    }

    object INameScope.FindName(string name)
    {
        VerifyAccess();
        return _nameScope.FindName(name);
    }

    bool IQueryAmbient.IsAmbientPropertyAvailable(string propertyName) => propertyName switch
    {
        "Resources" => _resources is not null,
        "Template" => _hasContent,
        _ => true,
    };
}
