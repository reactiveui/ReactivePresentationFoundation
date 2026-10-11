// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Provides a writable property whose original object must still be retrieved.</summary>
public sealed class SetterParent
{
    /// <summary>Initializes a new instance of the <see cref="SetterParent"/> class.</summary>
    public SetterParent() => GetterParent.Constructions++;

    /// <summary>Gets the constructor-created child retained independently of the setter.</summary>
    public GetterNode OriginalChild { get; } = new();

    /// <summary>Gets or sets the child; any setter invocation is observable.</summary>
    public GetterNode Child
    {
        get
        {
            GetterParent.GetterCalls++;
            GetterParent.GetterAction?.Invoke();
            return GetterParent.ReturnNull ? null! : field ?? OriginalChild;
        }

        set
        {
            GetterParent.SetterCalls++;
            field = value;
        }
    }

    /// <summary>Gets or sets the scalar written after the child scope closes.</summary>
    public string? Label { get; set; }
}
