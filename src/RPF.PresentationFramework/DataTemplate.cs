// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Controls;
using System.Windows.Markup;

namespace System.Windows;

#nullable disable annotations

/// <summary>Creates a fresh visual tree for a data item.</summary>
[DictionaryKeyProperty("DataTemplateKey")]
public class DataTemplate : FrameworkTemplate
{
    /// <summary>The diagnostic for a mismatched content presenter.</summary>
    private static readonly CompositeFormat TargetMismatchMessage = CompositeFormat.Parse("'{0}' ControlTemplate TargetType does not match templated type '{1}'.");

    /// <summary>Associates each generated root with its definition without retaining retired roots.</summary>
    private static readonly ConditionalWeakTable<FrameworkElement, ContentAssociation> ContentTemplates = new();

    /// <summary>The data type used by implicit resource lookup.</summary>
    private object _dataType;

    /// <summary>The lazily allocated trigger definitions.</summary>
    private TriggerCollection _triggers;

    /// <summary>The owner-aware factory supplied by the portable XAML compiler.</summary>
    private Func<object, Action<DependencyObject>, FrameworkElement> _compiledFactory;

    /// <summary>Initializes a new instance of the <see cref="DataTemplate"/> class.</summary>
    public DataTemplate()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DataTemplate"/> class.</summary>
    /// <param name="dataType">The data type described by this template.</param>
    public DataTemplate(object dataType)
    {
        TemplateKey.ValidateDataType(dataType, nameof(dataType));
        _dataType = dataType;
    }

    /// <summary>Gets or sets the data type described by this template.</summary>
    [DefaultValue(null)]
    [Ambient]
    public object DataType
    {
        get => _dataType;
        set
        {
            TemplateKey.ValidateDataType(value, nameof(value));
            CheckSealed();
            _dataType = value;
        }
    }

    /// <summary>Gets or sets the visual factory.</summary>
    public Func<object, FrameworkElement> Factory
    {
        get => field;
        set
        {
            CheckSealed();
            _compiledFactory = null;
            field = value;
            StandaloneFactory = value is null ? null : () => CreateContent(null);
            ContentVersion++;
        }
    }

    /// <summary>Gets the implicit resource key for this template's data type.</summary>
    public object DataTemplateKey => DataType is null ? null : new DataTemplateKey(DataType);

    /// <summary>Gets the triggers belonging to this template definition.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [DependsOn("VisualTree")]
    [DependsOn("Template")]
    public TriggerCollection Triggers
    {
        get
        {
            if (_triggers is null)
            {
                _triggers = [];
                if (IsSealed)
                {
                    new StyleSealContext().Visit(_triggers);
                }
            }

            return _triggers;
        }
    }

    /// <inheritdoc/>
    internal override Type TargetTypeInternal => typeof(ContentPresenter);

    /// <summary>Gets whether generated construction assigns template ownership before initialization.</summary>
    internal bool HasCompiledFactory => _compiledFactory is not null;

    /// <inheritdoc/>
#nullable enable annotations
    internal override TriggerCollection? TriggersInternal => _triggers;
#nullable disable annotations

    /// <summary>Associates a root only after the content pipeline retains it.</summary>
    /// <param name="element">The admitted root.</param>
    /// <param name="owner">The retaining content owner.</param>
    /// <param name="template">The creating template.</param>
    /// <param name="initializedNodes">The nodes provisionally assigned to a presenter.</param>
    internal static void AssociateContent(FrameworkElement element, ContentPresentation owner, DataTemplate template, List<FrameworkElement> initializedNodes)
    {
        if (ContentTemplates.Remove(element, out var previous))
        {
            previous.Triggers?.Detach();
        }

        ContentTemplates.Add(element, new(owner, template, initializedNodes));
    }

    /// <summary>
    /// Applies the triggers of a data template to the tree it created for a content control: the control is the templated parent of the tree,
    /// so a property trigger without a source name reads it, and the data triggers read the item through the root of the tree.
    /// </summary>
    /// <param name="element">The root of the tree, which the content control retains.</param>
    /// <param name="template">The template that created the tree.</param>
    internal static void ApplyTriggers(FrameworkElement element, DataTemplate template)
    {
        if (template.TriggersInternal is not { Count: > 0 } triggers || !ContentTemplates.TryGetValue(element, out var association) ||
            association.Triggers is not null || !association.Owner.TryGetTarget(out var owner))
        {
            return;
        }

        var applied = new TemplateTriggerEvaluator(
            owner.Element,
            template,
            triggers,
            name => owner.FindDataTemplateName(template, name, out _),
            element,
            () => OwnsContent(element, template));
        if (!OwnsContent(element, template))
        {
            applied.Detach();
            return;
        }

        association.Triggers = applied;
    }

    /// <summary>Releases a retiring root before callbacks can reuse it.</summary>
    /// <param name="element">The retiring root.</param>
    internal static void ReleaseContent(FrameworkElement element)
    {
        if (!ContentTemplates.TryGetValue(element, out var association))
        {
            return;
        }

        _ = ContentTemplates.Remove(element);
        try
        {
            association.Triggers?.Detach();
        }
        finally
        {
            ReleaseNodes(association);
        }
    }

    /// <summary>Reads only a definition still retained by its actual content owner.</summary>
    /// <param name="element">The generated visual root.</param>
    /// <returns>The retained definition, or null.</returns>
    internal static DataTemplate GetContentTemplate(FrameworkElement element) =>
        ContentTemplates.TryGetValue(element, out var association) &&
        association.Owner.TryGetTarget(out var owner) && owner.RetainsContentVisual(element)
            ? association.Template
            : null;

    /// <summary>Checks the actual definition of a retained data visual.</summary>
    /// <param name="element">The retained root.</param>
    /// <param name="template">The requested definition.</param>
    /// <returns>Whether the root still belongs to the definition.</returns>
    internal static bool OwnsContent(FrameworkElement element, DataTemplate template) =>
        ReferenceEquals(GetContentTemplate(element), template);

    /// <summary>Creates and initializes the visual tree for an item.</summary>
    /// <param name="item">The data item.</param>
    /// <param name="initialize">Optional owner assignment before template nodes initialize.</param>
    /// <returns>The new visual tree.</returns>
    internal FrameworkElement CreateContent(object item, Action<DependencyObject> initialize = null)
    {
        var element = ConstructContent(item, initialize);
        if (element is null)
        {
            return null;
        }

        ValidateContentOwnership(element);

        if (Factory is not null && _compiledFactory is null)
        {
            if (initialize is not null)
            {
                InitializeFactoryTree(element, initialize);
            }

            element.DataContext = item;
        }

        return element;
    }

    /// <summary>Installs generated construction while preserving the public portable factory adapter.</summary>
    /// <param name="factory">The generated owner-aware constructor.</param>
    internal void SetCompiledFactory(Func<object, Action<DependencyObject>, FrameworkElement> factory)
    {
        Factory = item => factory(item, CompiledTemplate.IgnoreNode);
        _compiledFactory = factory;
        StandaloneFactory = () =>
        {
            Seal();
            return CompiledTemplate.LoadStandalone(factory, null);
        };
    }

    /// <inheritdoc/>
    internal override bool TryFindDataTemplateName(string name, FrameworkElement templatedParent, out object result)
    {
        result = null;
        if (templatedParent is not ContentPresenter presenter)
        {
            return false;
        }

        result = presenter.FindDataTemplateName(this, name, out var associated);
        return associated;
    }

    /// <inheritdoc/>
    protected override void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
        ArgumentNullException.ThrowIfNull(templatedParent);
        if (templatedParent is ContentPresenter)
        {
            return;
        }

        throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, TargetMismatchMessage, nameof(ContentPresenter), templatedParent.GetType().Name));
    }

    /// <summary>Clears the provisional ownership of the nodes of a released association.</summary>
    /// <param name="association">The released association.</param>
    private static void ReleaseNodes(ContentAssociation association)
    {
        if (!association.Owner.TryGetTarget(out var owner))
        {
            return;
        }

        foreach (var node in association.InitializedNodes)
        {
            if (ReferenceEquals(node.RawTemplatedParent, owner.Element))
            {
                node.RawTemplatedParent = null;
            }
        }
    }

    /// <summary>Assigns an owner to uninitialized visuals returned by a portable factory.</summary>
    /// <param name="visual">The current visual in the factory result.</param>
    /// <param name="initialize">The presenter's owner assignment callback.</param>
    private static void InitializeFactoryTree(Visual visual, Action<DependencyObject> initialize)
    {
        initialize(visual);
        foreach (var child in visual.VisualChildren)
        {
            if (child is FrameworkElement element &&
                (element.RawTemplatedParent is not null || ContentPresentation.Of(visual)?.RetainsContentVisual(element) == true))
            {
                continue;
            }

            InitializeFactoryTree(child, initialize);
        }
    }

    /// <summary>Accepts an unowned result or the canonical root provisionally admitted by its presenter.</summary>
    /// <param name="element">The constructed root.</param>
    private void ValidateContentOwnership(FrameworkElement element)
    {
        if ((Factory is null || _compiledFactory is not null) && element.RawTemplatedParent is ContentPresenter presenter &&
            presenter.RetainsContentVisual(element) && ReferenceEquals(GetContentTemplate(element), this))
        {
            return;
        }

        if (element.ParentVisual is null && GetContentTemplate(element) is null)
        {
            return;
        }

        throw new InvalidOperationException("A data template factory must return an unowned visual.");
    }

    /// <summary>Invokes the active template construction strategy.</summary>
    /// <param name="item">The presented data item.</param>
    /// <param name="initialize">The optional owner initialization callback.</param>
    /// <returns>The newly constructed visual, or null for an empty definition.</returns>
    private FrameworkElement ConstructContent(object item, Action<DependencyObject> initialize)
    {
        if (_compiledFactory is { } compiledFactory)
        {
            Seal();
            return CompiledTemplate.Construct(compiledFactory, item, initialize ?? CompiledTemplate.IgnoreNode);
        }

        if (Factory is { } factory)
        {
            return factory(item) ?? throw new InvalidOperationException("A data template factory must return a visual.");
        }

        Seal();
        return LoadContent(initialize) as FrameworkElement;
    }

    /// <summary>Retains a definition without retaining its content owner.</summary>
    /// <param name="owner">The retaining content owner.</param>
    /// <param name="template">The creating template.</param>
    /// <param name="initializedNodes">The nodes assigned to the retaining presenter.</param>
    private sealed class ContentAssociation(ContentPresentation owner, DataTemplate template, List<FrameworkElement> initializedNodes)
    {
        /// <summary>Gets the retaining content owner.</summary>
        internal WeakReference<ContentPresentation> Owner { get; } = new(owner);

        /// <summary>Gets the creating definition.</summary>
        internal DataTemplate Template { get; } = template;

        /// <summary>Gets the nodes whose provisional template ownership was retained.</summary>
        internal List<FrameworkElement> InitializedNodes { get; } = initializedNodes;

        /// <summary>Gets or sets the evaluation of the triggers of the definition for the tree.</summary>
        internal TemplateTriggerEvaluator Triggers { get; set; }
    }
}
