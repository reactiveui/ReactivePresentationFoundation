// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides a read-only list of the buttons on a stylus device.</summary>
public class StylusButtonCollection : ReadOnlyCollection<StylusButton>
{
    /// <summary>Initializes a new instance of the <see cref="StylusButtonCollection"/> class over a list.</summary>
    /// <param name="list">The buttons to expose.</param>
    internal StylusButtonCollection(IList<StylusButton> list)
        : base(list)
    {
    }

    /// <summary>Finds a button by its identifier.</summary>
    /// <param name="buttonGuid">The button identifier.</param>
    /// <returns>The matching button, or null when the stylus has no such button.</returns>
    public StylusButton GetStylusButtonByGuid(Guid buttonGuid)
    {
        foreach (var button in this)
        {
            if (button.Guid == buttonGuid)
            {
                return button;
            }
        }

        return null;
    }
}

#nullable restore annotations
