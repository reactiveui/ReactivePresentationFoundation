// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Markup;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides control template behavior.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[DictionaryKeyProperty("TargetType")]
public class ControlTemplate : FrameworkTemplate
{
    /// <summary>The diagnostic for using an unassociated control template.</summary>
    private const string UnassociatedControlMessage = "ControlTemplate must be associated with a Control by setting the Control.Template property before it is used to template that Control.";

    /// <summary>The diagnostic for a mismatched instance type.</summary>
    private static readonly CompositeFormat TargetMismatchMessage = CompositeFormat.Parse("'{0}' ControlTemplate TargetType does not match templated type '{1}'.");

    /// <summary>The diagnostic for an unsupported target type.</summary>
    private static readonly CompositeFormat InvalidTargetMessage = CompositeFormat.Parse(
        "ControlTemplate's TargetType must be Control, Page, PageFunctionBase or a subclass of the same. '{0}' type is not valid.");

    /// <summary>Gets the explicit control target type.</summary>
    private Type _targetType;

    /// <summary>The lazily allocated trigger definitions.</summary>
    private TriggerCollection _triggers;

    /// <summary>The owner-aware factory supplied by the portable XAML compiler.</summary>
    private Func<Control, Action<DependencyObject>, FrameworkElement> _compiledFactory;

    /// <summary>Initializes a new instance of the <see cref="ControlTemplate"/> class.</summary>
    public ControlTemplate()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ControlTemplate"/> class.</summary>
    /// <param name="targetType">The targetType value.</param>
    public ControlTemplate(Type targetType)
    {
        ValidateTargetType(targetType, nameof(targetType));
        _targetType = targetType;
    }

    /// <summary>Gets or sets the target type.</summary>
    [Ambient]
    [DefaultValue(null)]
    public Type TargetType
    {
        get => _targetType;
        set
        {
            ValidateTargetType(value, nameof(value));
            CheckSealed();
            _targetType = value;
        }
    }

    /// <summary>Gets or sets the factory.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Control, FrameworkElement> Factory
    {
        get => field;
        set
        {
            CheckSealed();
            _compiledFactory = null;
            StandaloneFactory = null;
            field = value;
            ContentVersion++;
        }
    }

    /// <summary>Gets the triggers evaluated against the templated control.</summary>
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

    /// <summary>Gets whether either canonical content or a portable factory is available.</summary>
    internal bool HasTemplateContent => Factory is not null || VisualTree is not null || HasContent;

    /// <summary>Gets whether the portable compiler supplies canonical template construction.</summary>
    internal bool HasCompiledFactory => _compiledFactory is not null;

    /// <inheritdoc/>
    internal override Type TargetTypeInternal => TargetType ?? typeof(Control);

    /// <inheritdoc/>
#nullable enable annotations
    internal override TriggerCollection? TriggersInternal => _triggers;
#nullable disable annotations

    /// <summary>Constructs content through the active canonical or portable definition.</summary>
    /// <param name="owner">The control receiving the template.</param>
    /// <param name="initialize">The initialization applied to each factory node.</param>
    /// <returns>The fresh control visual.</returns>
    internal FrameworkElement CreateContent(Control owner, Action<DependencyObject> initialize)
    {
        ValidateTemplatedParent(owner);
        if (_compiledFactory is { } compiledFactory)
        {
            Seal();
            return CompiledTemplate.Construct(compiledFactory, owner, initialize);
        }

        if (Factory is { } factory)
        {
            return factory(owner);
        }

        Seal();
        return LoadContent(initialize) as FrameworkElement;
    }

    /// <summary>Installs generated construction while preserving the public portable factory adapter.</summary>
    /// <param name="factory">The generated owner-aware constructor.</param>
    internal void SetCompiledFactory(Func<Control, Action<DependencyObject>, FrameworkElement> factory)
    {
        Factory = owner => factory(owner, CompiledTemplate.IgnoreNode);
        _compiledFactory = factory;
        StandaloneFactory = () =>
        {
            Seal();
            return CompiledTemplate.LoadStandalone(factory, (Control)null);
        };
    }

    /// <inheritdoc/>
    protected override void ValidateTemplatedParent(FrameworkElement templatedParent)
    {
        ArgumentNullException.ThrowIfNull(templatedParent);
        if (TargetType is { } type && !type.IsInstanceOfType(templatedParent))
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, TargetMismatchMessage, type.Name, templatedParent.GetType().Name));
        }

        if (templatedParent is Control control && ReferenceEquals(control.Template, this))
        {
            return;
        }

        throw new ArgumentException(UnassociatedControlMessage);
    }

    /// <summary>Validates the type before checking sealed state.</summary>
    /// <param name="targetType">The proposed control target type.</param>
    /// <param name="parameterName">The canonical exception parameter.</param>
    private static void ValidateTargetType(Type targetType, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(targetType, parameterName);
        if (typeof(Control).IsAssignableFrom(targetType))
        {
            return;
        }

        throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, InvalidTargetMessage, targetType.Name));
    }
}
