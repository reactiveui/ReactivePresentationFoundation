if (args is ["--guard-controls", var manifest])
{
    ClosureControls.Run(manifest);
    return;
}
ClosureGuard.Verify(args);
EditableAddItemReferenceCaller.VerifyAll();
Console.WriteLine("PASS genuine SDK interface consumer dispatch, identity, inheritance and abstract-body assertions against physical actual eight-assembly closure.");
