if (args[0] == "pe") PeContracts.Verify(args[1], args.Length > 2 ? args[2] : null);
else if (args[0] == "baseline")
{
    if (args.Length != 3) throw new ArgumentException("baseline <authoritative-original-directory> <independently-sealed-original-manifest>");
    BaselineGuard.Verify(args[1], args[2]);
}
else if (args[0] == "closure") ClosureGuard.Verify(args[1]);
else FullMetadata.Run(args);
