// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Supplies construction, conversion and markup extension services.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The canonical dependency-property identifier type without introducing a WindowsBase dependency.</summary>
    private const string DependencyPropertyTypeName = "System.Windows.DependencyProperty";

    /// <summary>The canonical binding-expression base type without introducing a PresentationFramework dependency.</summary>
    private const string BindingExpressionBaseTypeName = "System.Windows.Data.BindingExpressionBase";

    /// <summary>The canonical binding markup base type without introducing a PresentationFramework dependency.</summary>
    private const string BindingBaseTypeName = "System.Windows.Data.BindingBase";

    /// <summary>Identifies a service context created by this writer.</summary>
    /// <param name="context">The context to examine.</param>
    /// <returns>Whether the context belongs to the XAML writer.</returns>
    internal static bool IsWriterServiceContext(ITypeDescriptorContext context) => context is WriterServiceProvider;

    /// <summary>Captures a value operation's destination and access to writer services.</summary>
    private sealed partial class WriterServiceProvider : ITypeDescriptorContext, IProvideValueTarget, IRootObjectProvider,
        IXamlSchemaContextProvider, IXamlNameResolver, IXamlNamespaceResolver, IXamlTypeResolver,
        IDestinationTypeProvider, IAmbientProvider, IUriContext, IXamlLineInfo
    {
        /// <summary>The writer supplying graph and schema state.</summary>
        private readonly XamlObjectWriter _writer;

        /// <summary>The object receiving the provided value.</summary>
        private readonly ObjectFrame _target;

        /// <summary>The destination member for the value operation.</summary>
        private readonly XamlMember _member;

        /// <summary>Whether markup extension target services follow the live parent scope.</summary>
        private readonly bool _useLiveParent;

        /// <summary>The independent context used only by a delayed reparse provider.</summary>
        private SavedAmbientContext _reparseContext;

        /// <summary>The independently mutable base URI of a delayed reparse.</summary>
        private Uri _reparseBaseUri;

        /// <summary>Initializes a new instance of the <see cref="WriterServiceProvider"/> class.</summary>
        /// <param name="writer">The writer providing services.</param>
        /// <param name="target">The destination object frame.</param>
        /// <param name="member">The destination member.</param>
        /// <param name="useLiveParent">Whether target services follow the current parent scope.</param>
        internal WriterServiceProvider(XamlObjectWriter writer, ObjectFrame target, XamlMember member, bool useLiveParent)
        {
            _writer = writer;
            _target = target;
            _member = member;
            _useLiveParent = useLiveParent;
        }

        /// <inheritdoc/>
        public event EventHandler OnNameScopeInitializationComplete
        {
            add => _writer.AddNameScopeCompletionSubscriber(value, ContextNameScope);
            remove => _writer.RemoveNameScopeCompletionSubscriber(value);
        }

        /// <inheritdoc/>
        public object TargetObject => _useLiveParent && _reparseContext is null ? ReadServiceTarget().Instance : _target?.Instance;

        /// <inheritdoc/>
        public object TargetProperty => ResolveTargetProperty();

        /// <inheritdoc/>
        public object RootObject => _reparseContext is { } context ? context.RootObject : _writer.ReadRootObjectContext();

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext => _writer._schemaContext;

        /// <inheritdoc/>
        public bool IsFixupTokenAvailable => !_nameResolutionComplete && _writer.Current is not null;

        /// <inheritdoc/>
        public bool HasLineInfo => LineNumber != 0 || LinePosition != 0;

        /// <inheritdoc/>
        public int LineNumber => _reparseContext is null ? _writer._lineNumber : 0;

        /// <inheritdoc/>
        public int LinePosition => _reparseContext is null ? _writer._linePosition : 0;

        /// <inheritdoc/>
        public IContainer Container => null;

        /// <inheritdoc/>
        public object Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor PropertyDescriptor => null;

        /// <inheritdoc/>
        public Uri BaseUri
        {
            get => _reparseContext is null ? _writer._baseUri : _reparseBaseUri;
            set => throw new InvalidOperationException("This setter is not intended to be used directly from your code. Do not call this setter.");
        }

        /// <summary>Gets whether reflection discovery is available for foreign implementations.</summary>
        [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
        [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
#if RPF_REGISTERED_TYPES_ONLY
        private static bool ReflectionFallbackEnabled => false;
#else
        private static bool ReflectionFallbackEnabled =>
            AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
#endif

        /// <inheritdoc/>
        public object GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);
            if (serviceType == typeof(IXamlObjectWriterFactory))
            {
                return new WriterFactoryService(_writer, this);
            }

            return serviceType.IsInstanceOfType(this) ? this : null;
        }

        /// <inheritdoc/>
        public Type GetDestinationType() => ReadServiceMember()?.Type.UnderlyingType;

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
            // Construction services have no component change tracking to update.
        }

        /// <summary>Creates a fully initialized value operation provider.</summary>
        /// <param name="writer">The writer providing services.</param>
        /// <param name="target">The destination object frame.</param>
        /// <param name="member">The destination member.</param>
        /// <param name="useLiveParent">Whether markup target services follow the current parent.</param>
        /// <returns>The value operation provider.</returns>
        internal static WriterServiceProvider Create(XamlObjectWriter writer, ObjectFrame target, XamlMember member, bool useLiveParent = false)
        {
            return new(writer, target, member, useLiveParent);
        }

        /// <summary>Checks whether binding markup installed its returned expression on its target.</summary>
        /// <param name="extension">The evaluated markup extension.</param>
        /// <param name="value">The value returned by the markup extension.</param>
        /// <returns>Whether binding markup already installed the returned expression.</returns>
        internal bool IsLocallyAssignedValue(MarkupExtension extension, object value)
        {
            if (extension is not IXamlBindingMarkup && !(ReflectionFallbackEnabled && IsForeignBindingMarkup(extension)))
            {
                return false;
            }

            var targetProperty = ResolveTargetProperty();
            var targetObject = TargetObject;
            if (targetObject is null || !string.Equals(targetProperty?.GetType().FullName, DependencyPropertyTypeName, StringComparison.Ordinal))
            {
                return false;
            }

            return extension is IXamlBindingMarkup binding
                ? binding.IsInstalledExpression(value, targetObject, targetProperty)
                : ReflectionFallbackEnabled && IsInstalledBindingExpression(targetObject, targetProperty, value);
        }

        /// <summary>Checks the ancestry of foreign binding markup without a framework reference.</summary>
        /// <param name="extension">The evaluated markup extension.</param>
        /// <returns>Whether the extension derives from the canonical binding base.</returns>
        private static bool IsForeignBindingMarkup(MarkupExtension extension)
        {
            for (var type = extension.GetType(); type is not null; type = type.BaseType)
            {
                if (string.Equals(type.FullName, BindingBaseTypeName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks the public identity exposed by an installed binding expression without referencing PresentationFramework.</summary>
        /// <param name="targetObject">The expected expression target.</param>
        /// <param name="targetProperty">The expected dependency-property identifier.</param>
        /// <param name="value">The markup extension result.</param>
        /// <returns>Whether the returned binding expression already owns this target and property.</returns>
        [RequiresUnreferencedCode("Foreign binding-expression implementations require reflection to discover target identities.")]
        private static bool IsInstalledBindingExpression(object targetObject, object targetProperty, object value)
        {
            var valueType = value?.GetType();
            while (valueType is not null && !string.Equals(valueType.FullName, BindingExpressionBaseTypeName, StringComparison.Ordinal))
            {
                valueType = valueType.BaseType;
            }

            if (valueType is null)
            {
                return false;
            }

            var expressionType = value.GetType();
            var expressionTarget = expressionType.GetProperty("Target", BindingFlags.Public | BindingFlags.Instance)?.GetValue(value);
            var expressionProperty = expressionType.GetProperty(nameof(TargetProperty), BindingFlags.Public | BindingFlags.Instance)?.GetValue(value);
            return ReferenceEquals(expressionTarget, targetObject) && ReferenceEquals(expressionProperty, targetProperty);
        }

        /// <summary>Reads the live markup target or the captured converter target.</summary>
        /// <returns>The target frame for this service operation.</returns>
        private ObjectFrame ReadServiceTarget() => _useLiveParent && _reparseContext is null ? _writer.ReadParentFrame() : _target;

        /// <summary>Reads the live markup member or the captured converter member.</summary>
        /// <returns>The destination member for this service operation.</returns>
        private XamlMember ReadServiceMember() => _useLiveParent && _reparseContext is null ? _writer.ReadParentFrame().Member : _member;

        /// <summary>Returns a dependency-property identifier when the XAML member fronts one.</summary>
        /// <returns>The canonical property identifier, or the ordinary reflected member.</returns>
        private object ResolveTargetProperty()
        {
            var member = ReadServiceMember();
            if (member is IProvideValueTarget target)
            {
                return target.TargetProperty;
            }

            var reflectedMember = member?.UnderlyingMember;
            return member is not null && (reflectedMember is PropertyInfo || (member.IsAttachable && reflectedMember is MethodInfo))
                ? ResolveDependencyProperty(reflectedMember, member)
                : reflectedMember;
        }

        /// <summary>Finds the dependency-property field corresponding to a reflected CLR or attachable property.</summary>
        /// <param name="reflectedMember">The CLR property or attachable accessor exposed by the schema member.</param>
        /// <param name="member">The schema member captured for property resolution.</param>
        /// <returns>The dependency-property identifier, or the reflected property when none exists.</returns>
        private object ResolveDependencyProperty(object reflectedMember, XamlMember member)
        {
            var ownerType = member.IsAttachable ? member.DeclaringType?.UnderlyingType : ReadServiceTarget()?.Instance?.GetType();
            var field = ownerType?.GetField(
                $"{member.Name}Property",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            return string.Equals(field?.FieldType.FullName, DependencyPropertyTypeName, StringComparison.Ordinal)
                ? field.GetValue(null) ?? reflectedMember
                : reflectedMember;
        }
    }

    /// <summary>Exposes child writer creation independently of value operation services.</summary>
    private sealed class WriterFactoryService : IXamlObjectWriterFactory
    {
        /// <summary>The schema shared by child writers.</summary>
        private readonly XamlSchemaContext _schemaContext;

        /// <summary>The parent settings at the time the service was requested.</summary>
        private readonly XamlObjectWriterSettings _parentSettings;

        /// <summary>The logical context retained independently of the parent writer.</summary>
        private readonly SavedAmbientContext _context;

        /// <summary>Initializes a new instance of the <see cref="WriterFactoryService"/> class.</summary>
        /// <param name="writer">The parent writer.</param>
        /// <param name="provider">The live or reparse context supplying ancestry.</param>
        internal WriterFactoryService(XamlObjectWriter writer, WriterServiceProvider provider)
        {
            _schemaContext = writer._schemaContext;
            _parentSettings = new(writer._settings);
            _context = new(provider, true);
        }

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            var writer = new XamlObjectWriter(_schemaContext, settings);
            _context.Initialize(writer);

            return writer;
        }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new(_parentSettings);
    }
}
