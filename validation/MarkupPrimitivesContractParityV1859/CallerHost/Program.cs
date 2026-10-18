ClosureGuard.Verify();
if (args.Contains("--guard-only", StringComparer.Ordinal)) return;
Fixture.Verify();
