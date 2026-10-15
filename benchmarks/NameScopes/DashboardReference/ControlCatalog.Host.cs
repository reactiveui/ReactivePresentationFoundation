using System.Windows;
using System.Windows.Controls;

namespace OperationsDashboard.Controls;

// Supplies only the existing generated field and catalog root for an independent same-source API fixture.
public sealed partial class ControlCatalog : UserControl
{
    private readonly StackPanel CatalogStack = new();

    public ControlCatalog()
    {
        NameScope.SetNameScope(this, new NameScope());
        RegisterName("CatalogRoot", this);
        Content = CatalogStack;
        InitializeNameScopeLab();
    }

    public static int Probe()
    {
        var first = new ControlCatalog();
        var second = new ControlCatalog();
        var initialFirst = first.NameScopeConsumerText;
        var initialSecond = second.NameScopeConsumerText;
        if (!first.VerifyNameScopeLab() || !second.VerifyNameScopeLab() || initialFirst != initialSecond) return 1;
        if (!first.SwapNameScopeSource() || first.NameScopeConsumerText == initialFirst || second.NameScopeConsumerText != initialSecond) return 2;
        if (!first.SwapNameScopeSource() || first.NameScopeConsumerText != initialFirst || first.NameScopeSwapCount != 2) return 3;
        return first.VerifyNameScopeLab() && second.VerifyNameScopeLab() ? 31 : 4;
    }
}
