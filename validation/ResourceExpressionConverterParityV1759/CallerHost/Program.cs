ClosureGuard.Verify();
if (args.Contains("--guard-only", StringComparer.Ordinal)) return;
ResourceExpressionConverterReferenceCaller.VerifyAll();
Console.WriteLine("PASS SDK-reference ResourceReferenceExpressionConverter caller against hash-guarded actual eight-assembly closure");
