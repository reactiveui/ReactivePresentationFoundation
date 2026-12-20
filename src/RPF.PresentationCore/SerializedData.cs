// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/winforms v11.0.0, src/System.Private.Windows.Core/src/System/Private/Windows/Ole/BinaryFormatUtilities.cs.
using System.Diagnostics.CodeAnalysis;
using System.Formats.Nrbf;
using System.Globalization;
using System.Reflection.Metadata;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Windows.Nrbf;
using RPF;

namespace System.Windows.Ole;

/// <summary>
/// A .NET object that was put on the clipboard or in a drag in the binary format of the persistent object formats, read only when a consumer asks for a type.
/// </summary>
internal sealed class SerializedData
{
    /// <summary>The name of the switch that enables <c>BinaryFormatter</c> in the process.</summary>
    internal const string BinaryFormatterSwitch = "System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization";

    /// <summary>The name of the switch that enables <c>BinaryFormatter</c> for the clipboard and drag and drop.</summary>
    internal const string ClipboardSwitch = "Windows.ClipboardDragDrop.EnableUnsafeBinaryFormatterSerialization";

    /// <summary>The message when <c>BinaryFormatter</c> is disabled in the process.</summary>
    internal const string BinaryFormatterNotSupported =
        "BinaryFormatter serialization and deserialization are disabled within this application. See https://aka.ms/binaryformatter for more information.";

    /// <summary>The message when <c>BinaryFormatter</c> is disabled for the clipboard and drag and drop.</summary>
    internal const string BinaryFormatterNotSupportedInClipboard = "BinaryFormatter is not supported in clipboard or drag-and-drop operations.";

    /// <summary>The message when a predefined format holds an object that is not one of the supported types.</summary>
    internal const string UnexpectedClipboardType = "Clipboard contains an unexpected type.";

    /// <summary>The message when JSON data is damaged.</summary>
    internal const string JsonDeserializationFailed = "Failed to deserialize JSON data.";

    /// <summary>The message when an object that is not serializable is rendered for another process.</summary>
    private const string NotSerializable = "The data of the format is not a serializable object.";

    /// <summary>The result of OLE when the data cannot be rendered on the requested medium.</summary>
    private const int InvalidMedium = unchecked((int)0x80040069);

    /// <summary>The identifier that precedes a serialized object in the data of a format.</summary>
    private static readonly byte[] Prefix = new Guid(0xFD9EA796, 0x3B13, 0x4370, 0xA6, 0x79, 0x56, 0x10, 0x6B, 0xB2, 0x88, 0xFB).ToByteArray();

    /// <summary>The message when an object needs a resolver, with the type name.</summary>
    private static readonly CompositeFormat UseTypedApi = CompositeFormat.Parse(
        "Please use 'TryGetData<T>' APIs with a 'resolver' function that defines a set of allowed types to deserialize '{0}'.");

    /// <summary>The message when the type that JSON data names is not registered, with the type and assembly names.</summary>
    private static readonly CompositeFormat TypeNotRegistered = CompositeFormat.Parse(
        "Could not load type '{0}' from assembly '{1}'. Register the type with RuntimeTypeRegistry.RegisterTypeName when reflection discovery is off.");

    /// <summary>The names of the formats that WPF defines.</summary>
    private static readonly HashSet<string> PredefinedFormats =
    [
        with(comparer: StringComparer.Ordinal),
        "Text", "UnicodeText", "DeviceIndependentBitmap", "Bitmap", "EnhancedMetafile", "MetaFilePict", "SymbolicLink", "DataInterchangeFormat", "TaggedImageFileFormat",
        "OEMText", "Palette", "PenData", "RiffAudio", "WaveAudio", "FileDrop", "Locale", "HTML Format", "Rich Text Format", "Csv", "System.String", "PersistentObject",
        "Xaml", "XamlPackage", "FileName", "FileNameW", "System.Drawing.Bitmap", "System.Drawing.Imaging.Metafile",
    ];

    /// <summary>The records of the object, without the identifier.</summary>
    private readonly byte[] _records;

    /// <summary>Initializes a new instance of the <see cref="SerializedData"/> class.</summary>
    /// <param name="records">The records of the object, without the identifier.</param>
    /// <param name="format">The name of the format that holds the object.</param>
    private SerializedData(byte[] records, string format)
    {
        _records = records;
        Format = format;
    }

    /// <summary>What reading the root of the records came to.</summary>
    private enum ReadOutcome
    {
        /// <summary>The object was read.</summary>
        Read,

        /// <summary>The object is of another type than the requested one.</summary>
        Refused,

        /// <summary>The object is of a type that only <c>BinaryFormatter</c> reads.</summary>
        Fallthrough,
    }

    /// <summary>Gets the name of the format that holds the object.</summary>
    internal string Format { get; }

    /// <summary>Gets the data of the format: the identifier followed by the records.</summary>
    internal byte[] Wire
    {
        get
        {
            var wire = new byte[Prefix.Length + _records.Length];
            Prefix.CopyTo(wire, 0);
            _records.CopyTo(wire, Prefix.Length);
            return wire;
        }
    }

    /// <summary>Tries to take the data of a format as a serialized object.</summary>
    /// <param name="wire">The data of the format.</param>
    /// <param name="format">The name of the format.</param>
    /// <param name="data">The serialized object.</param>
    /// <returns><see langword="true"/> when the data starts with the identifier.</returns>
    internal static bool TryParse(byte[] wire, string format, out SerializedData? data)
    {
        data = null;
        if (wire.Length < Prefix.Length || !wire.AsSpan(0, Prefix.Length).SequenceEqual(Prefix))
        {
            return false;
        }

        data = new(wire.AsSpan(Prefix.Length).ToArray(), format);
        return true;
    }

    /// <summary>Serializes an object without <c>BinaryFormatter</c>.</summary>
    /// <param name="value">The object.</param>
    /// <param name="format">The name of the format that will hold the object.</param>
    /// <returns>The serialized object, or null when the object is not of a type that is written without <c>BinaryFormatter</c>.</returns>
    internal static SerializedData? Create(object value, string format)
    {
        using MemoryStream stream = new();
        return NrbfObjectWriter.TryWriteObject(stream, value) ? new(stream.ToArray(), format) : null;
    }

    /// <summary>Gets whether the format is one of those that WPF defines, which only carry known types.</summary>
    /// <param name="format">The name of the format.</param>
    /// <returns><see langword="true"/> for a predefined format.</returns>
    internal static bool IsPredefinedFormat(string format) => PredefinedFormats.Contains(format);

    /// <summary>
    /// Gets whether WPF renders an object for another process as a serialized object: the persistent object format, or a serializable type.
    /// Every type that is written without <c>BinaryFormatter</c> is serializable, so this is asked only for the other types.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="format">The name of the format.</param>
    /// <returns><see langword="true"/> when the object is serialized; other objects are not rendered.</returns>
    internal static bool IsSerializable(object value, string format) =>
        format == DataFormats.Serializable
        || value is ISerializable or IJsonData or Enum or Delegate
        || value.GetType().IsDefined(typeof(SerializableAttribute), false);

    /// <summary>Tries to serialize an object as it is rendered for another process, without raising for an object that is not rendered.</summary>
    /// <param name="value">The object.</param>
    /// <param name="format">The name of the format.</param>
    /// <returns>The serialized object, or null when the object is not serializable, or is a type that a predefined format must not hold.</returns>
    internal static SerializedData? TrySerialize(object value, string format)
    {
        var written = Create(value, format);
        if (written is not null || !IsSerializable(value, format))
        {
            return written;
        }

        try
        {
            return SerializeUnknown(value, format);
        }
        catch (RestrictedTypeDeserializationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Serializes an object as it is rendered for another process.
    /// When the object needs <c>BinaryFormatter</c> and that is disabled or not available, the exception is written in its place, as WPF does.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="format">The name of the format.</param>
    /// <returns>The serialized object.</returns>
    /// <exception cref="NotSupportedException">The object is not serializable.</exception>
    /// <exception cref="RestrictedTypeDeserializationException">A predefined format holds an object of a type that only <c>BinaryFormatter</c> writes.</exception>
    internal static SerializedData Serialize(object value, string format)
    {
        var written = Create(value, format);
        if (written is not null)
        {
            return written;
        }

        return IsSerializable(value, format) ? SerializeUnknown(value, format) : throw new NotSupportedException(NotSerializable) { HResult = InvalidMedium };
    }

    /// <summary>Gets whether the process enables <c>BinaryFormatter</c>.</summary>
    /// <returns><see langword="true"/> when the switch is set, or not set at all.</returns>
    internal static bool BinaryFormatterEnabled() => !AppContext.TryGetSwitch(BinaryFormatterSwitch, out var enabled) || enabled;

    /// <summary>Gets whether the process enables <c>BinaryFormatter</c> for the clipboard and drag and drop.</summary>
    /// <returns><see langword="true"/> only when the switch is set.</returns>
    internal static bool ClipboardBinaryFormatterEnabled() => AppContext.TryGetSwitch(ClipboardSwitch, out var enabled) && enabled;

    /// <summary>Reads the object.</summary>
    /// <typeparam name="T">The type that the caller asks for, which is <see cref="object"/> when the call is not typed.</typeparam>
    /// <param name="typed">Whether the call names a type.</param>
    /// <param name="resolver">The function that binds type names for a typed call.</param>
    /// <param name="value">The object.</param>
    /// <returns>
    /// <see langword="true"/> when the object is of the type.
    /// An untyped call returns <see langword="false"/> for a predefined format that holds a class that only <c>BinaryFormatter</c> reads.
    /// </returns>
    /// <exception cref="NotSupportedException">The object needs a resolver or <c>BinaryFormatter</c>.</exception>
    internal bool TryRead<T>(bool typed, Func<TypeName, Type?>? resolver, out T? value)
    {
        value = default;
        if (typeof(T) == typeof(MemoryStream))
        {
            value = (T)(object)new MemoryStream(_records, false);
            return true;
        }

        var record = Decode();
        if (record is not null)
        {
            var outcome = ReadRecord(record, new(typeof(T), typed, resolver), out value);
            if (outcome != ReadOutcome.Fallthrough)
            {
                return outcome == ReadOutcome.Read;
            }
        }

        return EnsureBinaryFormatter(typed, resolver, out value);
    }

    /// <summary>Reads the root of a record.</summary>
    /// <typeparam name="T">The requested type.</typeparam>
    /// <param name="record">The record.</param>
    /// <param name="binder">The binder of the request.</param>
    /// <param name="value">The object.</param>
    /// <returns>Whether the object was read, is of another type, or needs <c>BinaryFormatter</c>.</returns>
    private static ReadOutcome TryReadRecord<T>(SerializationRecord record, Binder binder, out T? value)
    {
        value = default;
        var outcome = NrbfObjectReader.TryBindToType(record.TypeName, out var type) ? TryReadKnown(record, binder, type!, out value) : TryReadJson(record, binder, out value);
        if (outcome != ReadOutcome.Fallthrough)
        {
            return outcome;
        }

        return binder.Typed && !binder.Matches(record.TypeName) && !binder.BindToType(record.TypeName).IsAssignableTo(binder.Root)
            ? ReadOutcome.Refused
            : ReadOutcome.Fallthrough;
    }

    /// <summary>Reads a record of a type that the reader knows.</summary>
    /// <typeparam name="T">The requested type.</typeparam>
    /// <param name="record">The record.</param>
    /// <param name="binder">The binder of the request.</param>
    /// <param name="type">The known type of the record.</param>
    /// <param name="value">The object.</param>
    /// <returns>Whether the object was read, is of another type, or needs <c>BinaryFormatter</c>.</returns>
    private static ReadOutcome TryReadKnown<T>(SerializationRecord record, Binder binder, Type type, out T? value)
    {
        value = default;
        if (binder.Typed && type != binder.Root && !binder.BindToType(record.TypeName).IsAssignableTo(binder.Root))
        {
            return ReadOutcome.Refused;
        }

        if (NrbfObjectReader.TryGetObject(record, out var read) && read is T typedRead)
        {
            value = typedRead;
            return ReadOutcome.Read;
        }

        return NrbfObjectReader.IsFullySupportedType(type) ? ReadOutcome.Refused : ReadOutcome.Fallthrough;
    }

    /// <summary>Reads JSON data into the requested type.</summary>
    /// <typeparam name="T">The requested type.</typeparam>
    /// <param name="record">The record.</param>
    /// <param name="binder">The binder of the request.</param>
    /// <param name="value">The object.</param>
    /// <returns>Whether the object was read, is of another type, or is not JSON data.</returns>
    private static ReadOutcome TryReadJson<T>(SerializationRecord record, Binder binder, out T? value)
    {
        value = default;
        if (record.TypeName.AssemblyName?.FullName != IJsonData.CustomAssemblyName)
        {
            return ReadOutcome.Fallthrough;
        }

        if (record is not ClassRecord members
            || members.GetRawValue("<JsonBytes>k__BackingField") is not SZArrayRecord<byte> bytes
            || members.GetRawValue("<InnerTypeAssemblyQualifiedName>k__BackingField") is not string qualifiedName
            || !TypeName.TryParse(qualifiedName, out var innerName))
        {
            throw new SerializationException(JsonDeserializationFailed);
        }

        var bound = binder.BindToType(innerName);
        if (!bound.IsAssignableTo(binder.Root))
        {
            return ReadOutcome.Refused;
        }

        if (bound == typeof(object))
        {
            // The untyped methods, and a resolver that answers object, read the type that the data names, as WPF does.
            bound = FindStoredType(qualifiedName, innerName);
        }

        // The serializer raises its own exception when the type has no generated metadata and runtime reflection is off.
        if (JsonSerializer.Deserialize(bytes.GetArray(), DataObjectJsonResolverRegistry.GetTypeInfo(bound)) is not T typed)
        {
            return ReadOutcome.Refused;
        }

        value = typed;
        return ReadOutcome.Read;
    }

    /// <summary>Finds the type that JSON data names, for a read that is bound to <see cref="object"/>.</summary>
    /// <param name="qualifiedName">The assembly qualified name that the data stores.</param>
    /// <param name="name">The parsed name.</param>
    /// <returns>The type.</returns>
    /// <exception cref="TypeLoadException">The type is not found, or is not registered while reflection discovery is off.</exception>
    private static Type FindStoredType(string qualifiedName, TypeName name) => RuntimeTypeRegistry.ReflectionFallbackEnabled
        ? FindStoredTypeWithReflection(qualifiedName, name)
        : FindRegisteredStoredType(name);

    /// <summary>Finds the type that JSON data names as WPF does: by the assembly qualified name, then by the full name alone.</summary>
    /// <param name="qualifiedName">The assembly qualified name that the data stores.</param>
    /// <param name="name">The parsed name.</param>
    /// <returns>The type.</returns>
    [RequiresUnreferencedCode("The type that JSON data names is found by name in the loaded assemblies.")]
    private static Type FindStoredTypeWithReflection(string qualifiedName, TypeName name) =>
        Type.GetType(qualifiedName, throwOnError: false) ?? Type.GetType(name.FullName, throwOnError: true)!;

    /// <summary>Finds the type that JSON data names among the types registered with <see cref="RuntimeTypeRegistry.RegisterTypeName(Type)"/>.</summary>
    /// <param name="name">The parsed name.</param>
    /// <returns>The type.</returns>
    /// <exception cref="TypeLoadException">No loaded assembly of the name registers the type.</exception>
    private static Type FindRegisteredStoredType(TypeName name)
    {
        var assemblyName = name.AssemblyName?.Name;
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (var index = 0; index < assemblies.Length; index++)
        {
            var assembly = assemblies[index];
            if ((assemblyName is null || string.Equals(assembly.GetName().Name, assemblyName, StringComparison.Ordinal))
                && RuntimeTypeRegistry.TryGetRegisteredType(assembly, name.FullName, out var type))
            {
                return type;
            }
        }

        throw new TypeLoadException(string.Format(CultureInfo.InvariantCulture, TypeNotRegistered, name.FullName, assemblyName));
    }

    /// <summary>Serializes a serializable object that is not written without <c>BinaryFormatter</c>, writing the exception in its place when <c>BinaryFormatter</c> refuses it.</summary>
    /// <param name="value">The object.</param>
    /// <param name="format">The name of the format.</param>
    /// <returns>The serialized object or exception.</returns>
    /// <exception cref="RestrictedTypeDeserializationException">The format is a predefined format.</exception>
    private static SerializedData SerializeUnknown(object value, string format)
    {
        try
        {
            return SerializeWithBinaryFormatter(value, format);
        }
        catch (NotSupportedException exception) when (exception is not RestrictedTypeDeserializationException)
        {
            return Create(exception, format)!;
        }
    }

    /// <summary>Serializes an object that only <c>BinaryFormatter</c> writes, after the checks of the switches that WPF makes.</summary>
    /// <param name="value">The object.</param>
    /// <param name="format">The name of the format.</param>
    /// <returns>The serialized object.</returns>
    /// <exception cref="NotSupportedException"><c>BinaryFormatter</c> is disabled or not available.</exception>
    /// <exception cref="RestrictedTypeDeserializationException">The format is a predefined format.</exception>
    private static SerializedData SerializeWithBinaryFormatter(object value, string format)
    {
        if (!BinaryFormatterEnabled())
        {
            throw new NotSupportedException(BinaryFormatterNotSupported);
        }

        if (!ClipboardBinaryFormatterEnabled())
        {
            throw new NotSupportedException(BinaryFormatterNotSupportedInClipboard);
        }

        if (IsPredefinedFormat(format))
        {
            throw new RestrictedTypeDeserializationException(UnexpectedClipboardType);
        }

        using MemoryStream stream = new();
        BinaryFormatterBridge.Serialize(stream, value);
        return new(stream.ToArray(), format);
    }

    /// <summary>Raises what the clipboard raises when the object is of a type that only <c>BinaryFormatter</c> reads.</summary>
    /// <typeparam name="T">The requested type.</typeparam>
    /// <param name="typed">Whether the call names a type.</param>
    /// <param name="resolver">The resolver of the call.</param>
    /// <param name="value">The object that <c>BinaryFormatter</c> read.</param>
    /// <returns>
    /// Whether <c>BinaryFormatter</c> read an object of the type; <see langword="false"/> for an untyped call on a predefined format, which holds a class that it must not hold.
    /// </returns>
    /// <exception cref="NotSupportedException">The object needs a resolver or <c>BinaryFormatter</c>, which is not available.</exception>
    private bool EnsureBinaryFormatter<T>(bool typed, Func<TypeName, Type?>? resolver, out T? value)
    {
        value = default;
        if (typed && resolver is null)
        {
            throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, UseTypedApi, typeof(T).FullName));
        }

        if (!BinaryFormatterEnabled())
        {
            throw new NotSupportedException(BinaryFormatterNotSupported);
        }

        if (!ClipboardBinaryFormatterEnabled())
        {
            throw new NotSupportedException(BinaryFormatterNotSupportedInClipboard);
        }

        // The restricted type of WPF: a predefined format never reaches BinaryFormatter, and the untyped methods return null for it.
        if (IsPredefinedFormat(Format))
        {
            return typed ? throw new RestrictedTypeDeserializationException(UnexpectedClipboardType) : false;
        }

        using MemoryStream stream = new(_records, false);
        if (BinaryFormatterBridge.Deserialize(stream, new FormatterBinder(new(typeof(T), typed, resolver))) is not T read)
        {
            return false;
        }

        value = read;
        return true;
    }

    /// <summary>Reads the root of the records, and turns a type that the request does not allow into the restricted type exception for a predefined format.</summary>
    /// <typeparam name="T">The requested type.</typeparam>
    /// <param name="record">The record.</param>
    /// <param name="binder">The binder of the request.</param>
    /// <param name="value">The object.</param>
    /// <returns>Whether the object was read, is of another type, or needs <c>BinaryFormatter</c>.</returns>
    /// <exception cref="RestrictedTypeDeserializationException">A predefined format holds a type that the request does not allow.</exception>
    private ReadOutcome ReadRecord<T>(SerializationRecord record, Binder binder, out T? value)
    {
        value = default;
        try
        {
            return TryReadRecord(record, binder, out value);
        }
        catch (NotSupportedException exception) when (IsPredefinedFormat(Format) && exception is not RestrictedTypeDeserializationException)
        {
            throw new RestrictedTypeDeserializationException(UnexpectedClipboardType, exception);
        }
    }

    /// <summary>Decodes the records.</summary>
    /// <returns>The root record, or null when the records use a feature that the decoder does not support.</returns>
    private SerializationRecord? Decode()
    {
        try
        {
            using MemoryStream stream = new(_records, false);
            return NrbfDecoder.Decode(stream);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Binds the type names of the records to the types that a request allows.</summary>
    private sealed class Binder
    {
        /// <summary>The message when a resolver does not know a type, with the type name.</summary>
        private static readonly CompositeFormat InvalidResolver = CompositeFormat.Parse(
            "Type {0} is not found. If this type is allowed, please ensure that the 'resolver' function provided in 'TryGetData<T>' APIs supports it.");

        /// <summary>The resolver of the request.</summary>
        private readonly Func<TypeName, Type?>? _resolver;

        /// <summary>Initializes a new instance of the <see cref="Binder"/> class.</summary>
        /// <param name="root">The requested type.</param>
        /// <param name="typed">Whether the request names a type.</param>
        /// <param name="resolver">The resolver of the request.</param>
        internal Binder(Type root, bool typed, Func<TypeName, Type?>? resolver)
        {
            Root = root;
            Typed = typed;
            _resolver = resolver;
        }

        /// <summary>Gets the requested type.</summary>
        internal Type Root { get; }

        /// <summary>Gets a value indicating whether the request names a type.</summary>
        internal bool Typed { get; }

        /// <summary>Gets a value indicating whether the request has a resolver.</summary>
        internal bool HasResolver => _resolver is not null;

        /// <summary>Gets whether the requested type is the type of a name, ignoring the version of the assembly.</summary>
        /// <param name="name">The type name.</param>
        /// <returns><see langword="true"/> when the names are the same.</returns>
        internal bool Matches(TypeName name) =>
            TypeName.TryParse(Root.AssemblyQualifiedName, out var rootName) && rootName.FullName == name.FullName && rootName.AssemblyName?.Name == name.AssemblyName?.Name;

        /// <summary>Binds a type name.</summary>
        /// <param name="name">The type name.</param>
        /// <returns>The type.</returns>
        /// <exception cref="NotSupportedException">The request does not allow the type.</exception>
        internal Type BindToType(TypeName name) => TryBindToType(name, out var type)
            ? type!
            : throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, _resolver is null ? UseTypedApi : InvalidResolver, name.AssemblyQualifiedName));

        /// <summary>Tries to bind a type name.</summary>
        /// <param name="name">The type name.</param>
        /// <param name="type">The type.</param>
        /// <returns><see langword="true"/> when the request allows the type.</returns>
        private bool TryBindToType(TypeName name, out Type? type)
        {
            if (!Typed)
            {
                type = typeof(object);
                return true;
            }

            if (_resolver is null)
            {
                type = Matches(name) ? Root : null;
                return type is not null;
            }

            type = Resolve(name);
            if (type is null && Root != typeof(object) && !Root.IsInterface && NrbfObjectReader.TryBindToType(name, out type) && !NrbfObjectReader.IsFullySupportedType(type!))
            {
                type = null;
            }

            return type is not null;
        }

        /// <summary>Asks the resolver for a type, treating a throwing resolver as not knowing the type.</summary>
        /// <param name="name">The type name.</param>
        /// <returns>The type, or null.</returns>
        private Type? Resolve(TypeName name)
        {
            try
            {
                return _resolver!(name);
            }
            catch (Exception exception) when (exception is not (OutOfMemoryException or StackOverflowException or AccessViolationException))
            {
                return null;
            }
        }
    }

    /// <summary>Binds the type names that <c>BinaryFormatter</c> reads to the types that a request allows, as the type binder of WPF does.</summary>
    private sealed class FormatterBinder : SerializationBinder
    {
        /// <summary>The binder of the request.</summary>
        private readonly Binder _binder;

        /// <summary>Initializes a new instance of the <see cref="FormatterBinder"/> class.</summary>
        /// <param name="binder">The binder of the request.</param>
        internal FormatterBinder(Binder binder) => _binder = binder;

        /// <inheritdoc/>
        public override Type? BindToType(string assemblyName, string typeName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(assemblyName);
            ArgumentException.ThrowIfNullOrWhiteSpace(typeName);

            // The untyped methods let BinaryFormatter bind any type once both switches are set.
            if (!_binder.Typed)
            {
                return null;
            }

            // A typed request never reaches BinaryFormatter without a resolver.
            if (!_binder.HasResolver)
            {
                throw new InvalidOperationException();
            }

            return _binder.BindToType(TypeName.Parse($"{typeName}, {assemblyName}"));
        }
    }
}
