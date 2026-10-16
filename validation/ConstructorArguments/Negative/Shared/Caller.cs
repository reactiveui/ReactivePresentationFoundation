using System.Windows.Markup;
[ConstructorArgument("invalid")]
public sealed class InvalidTarget;
public sealed class DuplicateTarget
{
    [ConstructorArgument("first"), ConstructorArgument("second")]
    public int Value => 1;
}
