# Static oracle entrypoint inspection

`Program.cs` reads the supplied managed PE metadata and checks that its entrypoint is named `Main` and has `System.STAThreadAttribute`. It hashes the inspected file and emits JSON, returning zero only for that condition. It does not load or execute the oracle assembly or Windows runtime code.

The actual V2342 result is retained at `../records/oracle-sta-v2342.json`; it passed for Oracle SHA-256 `6e64f18a97fc15797836b56496cff339e86ca1eb4bac9b12ca080f8a7931cd88`. This checks the compiled entrypoint attribute only. The runtime oracle separately rejects a non-STA thread and records its apartment when run on Windows.

Root can build `Inspector.csproj` and pass an absolute Oracle DLL path as the inspector's sole argument. No binary or build-output directory is published here.
