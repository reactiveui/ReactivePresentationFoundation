using System.Windows.Markup;

[UsableDuringInitialization(true)]
[UsableDuringInitialization(false)]
public sealed class DuplicateClass;

public sealed class WrongTarget
{
    [UsableDuringInitialization(true)]
    public bool Value => true;
}
