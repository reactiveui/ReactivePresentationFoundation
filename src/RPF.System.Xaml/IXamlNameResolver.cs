// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Resolves names and supplies forward-reference services during a XAML operation.</summary>
public interface IXamlNameResolver
{
    /// <summary>Occurs when the provider's name scope has completed initialization.</summary>
#nullable disable annotations
    event EventHandler OnNameScopeInitializationComplete;
#nullable restore annotations

    /// <summary>Gets a value indicating whether the provider can create forward-reference tokens.</summary>
    bool IsFixupTokenAvailable { get; }

    /// <summary>Gets the names and corresponding objects visible in the current scope.</summary>
    /// <returns>The provider's visible name and object pairs.</returns>
#nullable disable annotations
    IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope();
#nullable restore annotations

    /// <summary>Requests a token for names that require later resolution.</summary>
    /// <param name="names">The names required by the operation.</param>
    /// <returns>The provider's forward-reference token.</returns>
#nullable disable annotations
    object GetFixupToken(IEnumerable<string> names);
#nullable restore annotations

    /// <summary>Requests a token with the consumer's direct-assignment policy.</summary>
    /// <param name="names">The names required by the operation.</param>
    /// <param name="canAssignDirectly">Whether resolved objects can be assigned directly.</param>
    /// <returns>The provider's forward-reference token.</returns>
#nullable disable annotations
    object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly);
#nullable restore annotations

    /// <summary>Resolves an object name in the current scope.</summary>
    /// <param name="name">The name to resolve.</param>
    /// <returns>The object reported by the provider.</returns>
#nullable disable annotations
    object Resolve(string name);
#nullable restore annotations

    /// <summary>Resolves an object name and reports its initialization state.</summary>
    /// <param name="name">The name to resolve.</param>
    /// <param name="isFullyInitialized">Receives whether the resolved object has completed initialization.</param>
    /// <returns>The object reported by the provider.</returns>
#nullable disable annotations
    object Resolve(string name, out bool isFullyInitialized);
#nullable restore annotations
}
