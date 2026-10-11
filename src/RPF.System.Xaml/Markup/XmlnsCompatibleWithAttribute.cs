// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Declares compatibility between an old and a new XML namespace.</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
#nullable disable annotations
public sealed class XmlnsCompatibleWithAttribute : Attribute
{
    /// <summary>The old XML namespace.</summary>
    private readonly string _oldNamespace;

    /// <summary>The new XML namespace.</summary>
    private readonly string _newNamespace;

    /// <summary>Initializes a new instance of the <see cref="XmlnsCompatibleWithAttribute"/> class.</summary>
    /// <param name="oldNamespace">The old XML namespace.</param>
    /// <param name="newNamespace">The new XML namespace.</param>
    public XmlnsCompatibleWithAttribute(string oldNamespace, string newNamespace)
    {
        ArgumentNullException.ThrowIfNull(oldNamespace);
        ArgumentNullException.ThrowIfNull(newNamespace);

        _oldNamespace = oldNamespace;
        _newNamespace = newNamespace;
    }

    /// <summary>Gets the new XML namespace.</summary>
    public string NewNamespace => _newNamespace;

    /// <summary>Gets the old XML namespace.</summary>
    public string OldNamespace => _oldNamespace;
}
#nullable restore annotations
