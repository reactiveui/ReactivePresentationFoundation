// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="PasswordBox"/> to automation clients without revealing its text.</summary>
public class PasswordBoxAutomationPeer : TextAutomationPeer, IValueProvider
{
    /// <summary>The adaptor that exposes the masked text of the password box, created when it is first asked for.</summary>
    private FlowTextAdaptor? _textPattern;

    /// <summary>Initializes a new instance of the <see cref="PasswordBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The password box.</param>
    public PasswordBoxAutomationPeer(PasswordBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    bool IValueProvider.IsReadOnly => false;

    /// <inheritdoc/>
    string IValueProvider.Value => throw new InvalidOperationException("The password value is not available to automation clients.");

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Value => this,
        PatternInterface.Text => _textPattern ??= new(this, new PasswordTextSurface((PasswordBox)Owner)),
        PatternInterface.Scroll => ScrollPatternSource.Get(this, ((PasswordBox)Owner).AutomationScrollViewer),
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    void IValueProvider.SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        ((PasswordBox)Owner).Password = value;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(PasswordBox);

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => true;
}
