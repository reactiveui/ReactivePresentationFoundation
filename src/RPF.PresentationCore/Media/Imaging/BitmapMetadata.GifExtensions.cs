// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides the GIF comment and application extension fields of constructed metadata.</summary>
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

    /// <summary>Recognizes the GIF schemas that hold comment and application extensions.</summary>
    /// <param name="name">The candidate schema name.</param>
    /// <returns>Whether the schema is a comment or application extension.</returns>
    private static bool IsExtensionSchemaName(string name) => name is CommentExtension or AppExtension;

    /// <summary>Validates a comment or application extension field.</summary>
    /// <param name="schema">The canonical schema name.</param>
    /// <param name="field">The field name as written.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The canonical field name and whether the value has the required type.</returns>
    /// <exception cref="ArgumentException">The field is not recognized.</exception>
    private static (string Name, bool Valid) GifExtensionField(string schema, string field, object value)
    {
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

        throw new ArgumentException("The GIF metadata field is not recognized.");
    }
}
