// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Supplies construction, conversion and markup extension services.</summary>
public partial class XamlObjectWriter
{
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
        internal WriterServiceProvider(XamlObjectWriter writer, ObjectFrame target, XamlMember member)
        {
            _writer = writer;
            _target = target;
            _member = member;
        }

        /// <inheritdoc/>
        public event EventHandler OnNameScopeInitializationComplete
        {
            add => _scopeComplete += value;
            remove => _scopeComplete -= value;
        }

        /// <inheritdoc/>
        public object TargetObject => _target?.Instance;

        /// <inheritdoc/>
        public object TargetProperty => _member?.UnderlyingMember;

        /// <inheritdoc/>
        public object RootObject => _writer._root;

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext => _writer._schemaContext;

        /// <inheritdoc/>
        public bool IsFixupTokenAvailable => _writer.Current is not null;

        /// <inheritdoc/>
        public IContainer Container => null;

        /// <inheritdoc/>
        public object Instance => TargetObject;

        /// <inheritdoc/>
        public PropertyDescriptor PropertyDescriptor => _member is null || TargetObject is null ? null : TypeDescriptor.GetProperties(TargetObject)[_member.Name];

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
        public Type GetDestinationType() => _member?.Type.UnderlyingType;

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
        /// <returns>The registered provider.</returns>
        internal static WriterServiceProvider Create(XamlObjectWriter writer, ObjectFrame target, XamlMember member)
        {
            var provider = new WriterServiceProvider(writer, target, member);
            writer._services.Add(provider);
            return provider;
        }

        /// <summary>Notifies consumers that the root name scope has finished initialization.</summary>
        internal void CompleteScope() => _scopeComplete?.Invoke(this, EventArgs.Empty);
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
