// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Supplies construction, conversion and markup extension services.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The canonical dependency-property identifier type without introducing a WindowsBase dependency.</summary>
    private const string DependencyPropertyTypeName = "System.Windows.DependencyProperty";

    /// <summary>The canonical binding-expression base type without introducing a PresentationFramework dependency.</summary>
    private const string BindingExpressionBaseTypeName = "System.Windows.Data.BindingExpressionBase";

    /// <summary>Captures a value operation's destination and access to writer services.</summary>
    private sealed partial class WriterServiceProvider : ITypeDescriptorContext, IProvideValueTarget, IRootObjectProvider,
        IXamlSchemaContextProvider, IXamlNameResolver, IXamlNamespaceResolver, IXamlTypeResolver,
        IDestinationTypeProvider, IAmbientProvider, IUriContext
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

        /// <summary>The handlers waiting for name scope completion.</summary>
        private EventHandler _scopeComplete;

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
            add => _scopeComplete += value;
            remove => _scopeComplete -= value;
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
        public bool IsFixupTokenAvailable => _writer.Current is not null;

        /// <inheritdoc/>
        public IContainer Container => null;

        /// <inheritdoc/>
        public object Instance => TargetObject;

        /// <inheritdoc/>
        public PropertyDescriptor PropertyDescriptor
        {
            get
            {
                var member = ReadServiceMember();
                var instance = TargetObject;
                return member is null || instance is null ? null : TypeDescriptor.GetProperties(instance)[member.Name];
            }
        }

        /// <inheritdoc/>
        public Uri BaseUri
        {
            get => _reparseContext is null ? _writer._baseUri : _reparseBaseUri;
            set
            {
                if (_reparseContext is null)
                {
                    _writer._baseUri = value;
                }
                else
                {
                    _reparseBaseUri = value;
                }
            }
        }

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
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
            // Construction services have no component change tracking to update.
        }

        /// <summary>Creates a fully initialized provider and registers it for scope completion.</summary>
        /// <param name="writer">The writer providing services.</param>
        /// <param name="target">The destination object frame.</param>
        /// <param name="member">The destination member.</param>
        /// <param name="useLiveParent">Whether markup target services follow the current parent.</param>
        /// <returns>The registered provider.</returns>
        internal static WriterServiceProvider Create(XamlObjectWriter writer, ObjectFrame target, XamlMember member, bool useLiveParent = false)
        {
            var provider = new WriterServiceProvider(writer, target, member, useLiveParent);
            writer._services.Add(provider);
            return provider;
        }

        /// <summary>Notifies consumers that the root name scope has finished initialization.</summary>
        internal void CompleteScope() => _scopeComplete?.Invoke(this, EventArgs.Empty);

        /// <summary>Checks whether a markup extension already installed its returned value in dependency-property storage.</summary>
        /// <param name="value">The value returned by the markup extension.</param>
        /// <returns>Whether the value is already the target's raw local value.</returns>
        internal bool IsLocallyAssignedValue(object value)
        {
            var targetProperty = ResolveTargetProperty();
            var targetObject = TargetObject;
            if (targetObject is null || !string.Equals(targetProperty?.GetType().FullName, DependencyPropertyTypeName, StringComparison.Ordinal))
            {
                return false;
            }

            return IsRawLocalValue(targetObject, targetProperty, value) || IsInstalledBindingExpression(targetObject, targetProperty, value);
        }

        /// <summary>Checks dependency-property storage without referencing WindowsBase.</summary>
        /// <param name="targetObject">The dependency object.</param>
        /// <param name="targetProperty">The dependency-property identifier.</param>
        /// <param name="value">The markup extension result.</param>
        /// <returns>Whether raw local storage contains the returned identity.</returns>
        private static bool IsRawLocalValue(object targetObject, object targetProperty, object value)
        {
            var reader = targetObject.GetType().GetMethod(
                "ReadLocalValue",
                BindingFlags.Public | BindingFlags.Instance,
                binder: null,
                [targetProperty.GetType()],
                modifiers: null);
            return reader is not null && ReferenceEquals(reader.Invoke(targetObject, [targetProperty]), value);
        }

        /// <summary>Checks the public identity exposed by an installed binding expression without referencing PresentationFramework.</summary>
        /// <param name="targetObject">The expected expression target.</param>
        /// <param name="targetProperty">The expected dependency-property identifier.</param>
        /// <param name="value">The markup extension result.</param>
        /// <returns>Whether the returned binding expression already owns this target and property.</returns>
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
