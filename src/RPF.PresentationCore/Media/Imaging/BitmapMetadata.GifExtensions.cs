// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides the GIF comment, application and plain text extension fields of constructed metadata.</summary>
public partial class BitmapMetadata
{
    /// <summary>The name of the comment extension schema.</summary>
    private const string CommentExtension = "commentext";

    /// <summary>The name of the application extension schema.</summary>
    private const string AppExtension = "appext";

    /// <summary>The comment text field.</summary>
    private const string TextEntryField = "TextEntry";

    /// <summary>The application identifier field.</summary>
    private const string ApplicationField = "Application";

    /// <summary>The application data field.</summary>
    private const string DataField = "Data";

    /// <summary>The size of the application identifier and authentication code.</summary>
    private const int ApplicationIdentifierSize = 11;

    /// <summary>The name of the plain text extension schema.</summary>
    private const string PlainTextExtension = "plaintext";

    /// <summary>The name of the logical screen descriptor schema.</summary>
    private const string LogicalScreenSchema = "logscrdesc";

    /// <summary>The signature field of the logical screen descriptor.</summary>
    private const string SignatureField = "Signature";

    /// <summary>The error reported for a field that the schema does not have.</summary>
    private const string UnknownFieldError = "The GIF metadata field is not recognized.";

    /// <summary>The size of the signature and version of a GIF file.</summary>
    private const int SignatureSize = 6;

    /// <summary>The fields of the logical screen descriptor and their value types.</summary>
    private static readonly (string Name, Type Type)[] LogicalScreenFields =
    [
        (SignatureField, typeof(byte[])),
        ("Width", typeof(ushort)),
        ("Height", typeof(ushort)),
        ("GlobalColorTableFlag", typeof(bool)),
        ("ColorResolution", typeof(byte)),
        ("SortFlag", typeof(bool)),
        ("GlobalColorTableSize", typeof(byte)),
        ("BackgroundColorIndex", typeof(byte)),
        ("PixelAspectRatio", typeof(byte)),
    ];

    /// <summary>The fields of the plain text extension and their value types.</summary>
    private static readonly (string Name, Type Type)[] PlainTextFields =
    [
        ("Left", typeof(ushort)),
        ("Top", typeof(ushort)),
        ("Width", typeof(ushort)),
        ("Height", typeof(ushort)),
        ("CellWidth", typeof(byte)),
        ("CellHeight", typeof(byte)),
        ("ForegroundColorIndex", typeof(byte)),
        ("BackgroundColorIndex", typeof(byte)),
        (TextEntryField, typeof(string)),
    ];

    /// <summary>Recognizes the GIF schemas of the container: the comment, application and plain text extensions and the logical screen descriptor.</summary>
    /// <param name="name">The candidate schema name.</param>
    /// <returns>Whether the schema is one of the container schemas.</returns>
    private static bool IsExtensionSchemaName(string name) => name is CommentExtension or AppExtension or PlainTextExtension or LogicalScreenSchema;

    /// <summary>Validates a comment or application extension field.</summary>
    /// <param name="schema">The canonical schema name.</param>
    /// <param name="field">The field name as written.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The canonical field name and whether the value has the required type.</returns>
    /// <exception cref="ArgumentException">The field is not recognized.</exception>
    private static (string Name, bool Valid) GifExtensionField(string schema, string field, object value)
    {
        if (schema == LogicalScreenSchema)
        {
            return LogicalScreenField(field, value);
        }

        if (schema == PlainTextExtension)
        {
            return PlainTextField(field, value);
        }

        if (schema == CommentExtension && string.Equals(field, TextEntryField, StringComparison.OrdinalIgnoreCase))
        {
            return (TextEntryField, value is string);
        }

        if (schema == AppExtension && string.Equals(field, ApplicationField, StringComparison.OrdinalIgnoreCase))
        {
            return (ApplicationField, value is byte[] { Length: ApplicationIdentifierSize });
        }

        if (schema == AppExtension && string.Equals(field, DataField, StringComparison.OrdinalIgnoreCase))
        {
            return (DataField, value is byte[]);
        }

        throw new ArgumentException(UnknownFieldError);
    }

    /// <summary>Validates a field of the logical screen descriptor.</summary>
    /// <param name="field">The field name as written.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The canonical field name and whether the value has the required type.</returns>
    /// <exception cref="ArgumentException">The field is not recognized.</exception>
    private static (string Name, bool Valid) LogicalScreenField(string field, object value)
    {
        foreach (var (name, type) in LogicalScreenFields)
        {
            if (string.Equals(name, field, StringComparison.OrdinalIgnoreCase))
            {
                return (name, value.GetType() == type && (name != SignatureField || value is byte[] { Length: SignatureSize }));
            }
        }

        throw new ArgumentException(UnknownFieldError);
    }

    /// <summary>Validates a field of the plain text extension.</summary>
    /// <param name="field">The field name as written.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The canonical field name and whether the value has the required type.</returns>
    /// <exception cref="ArgumentException">The field is not recognized.</exception>
    private static (string Name, bool Valid) PlainTextField(string field, object value)
    {
        for (var index = 0; index < PlainTextFields.Length; index++)
        {
            var (name, type) = PlainTextFields[index];
            if (string.Equals(name, field, StringComparison.OrdinalIgnoreCase))
            {
                return (name, value.GetType() == type);
            }
        }

        throw new ArgumentException(UnknownFieldError);
    }
}
