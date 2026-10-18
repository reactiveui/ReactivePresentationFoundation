if (args is ["--guard-controls", var manifest])
{
    ClosureControls.Run(manifest);
    return;
}
ClosureGuard.Verify(args);
ItemStorageReferenceCaller.VerifyAll();
Console.WriteLine("PASS genuine SDK interface consumer dispatch against guarded physical eight-assembly candidate closure.");
