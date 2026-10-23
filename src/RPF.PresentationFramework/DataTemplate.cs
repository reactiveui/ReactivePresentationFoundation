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

    /// <inheritdoc/>
#nullable enable annotations
    internal override TriggerCollection? TriggersInternal => _triggers;
#nullable disable annotations

    /// <summary>Associates a root only after the content pipeline retains it.</summary>
    /// <param name="element">The admitted root.</param>
    /// <param name="owner">The retaining content owner.</param>
    /// <param name="template">The creating template.</param>
    internal static void AssociateContent(FrameworkElement element, ContentControl owner, DataTemplate template)
    {
        _ = ContentTemplates.Remove(element);
        ContentTemplates.Add(element, new(owner, template));
    }

    /// <summary>Releases a retiring root before callbacks can reuse it.</summary>
    /// <param name="element">The retiring root.</param>
    internal static void ReleaseContent(FrameworkElement element) => ContentTemplates.Remove(element);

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
    /// <returns>The new visual tree.</returns>
    internal FrameworkElement CreateContent(object item)
    {
        FrameworkElement element;
        if (Factory is { } factory)
        {
            element = factory(item) ?? throw new InvalidOperationException("A data template factory must return a visual.");
        }
        else
        {
            Seal();
            element = LoadContent() as FrameworkElement;
        }

        if (element is null)
        {
            return null;
        }

        if (element.VisualParent is not null || GetContentTemplate(element) is not null)
        {
            throw new InvalidOperationException("A data template factory must return an unowned visual.");
        }

        element.DataContext = item;
        return element;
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

    /// <summary>Retains a definition without retaining its content owner.</summary>
    /// <param name="owner">The retaining content owner.</param>
    /// <param name="template">The creating template.</param>
    private sealed class ContentAssociation(ContentControl owner, DataTemplate template)
    {
        /// <summary>Gets the retaining content owner.</summary>
        internal WeakReference<ContentControl> Owner { get; } = new(owner);

        /// <summary>Gets the creating definition.</summary>
        internal DataTemplate Template { get; } = template;
    }
}
