# wsl2

`profile.json` describes a Fedora test machine that runs in **WSL2**, the Linux layer in Windows.
`Tests` checks that the installer refuses unsafe paths and wrong image or bundle digests.

## Run it

Run the installer tests:

```sh
dotnet test --project validation/wsl2/Tests/SetupTests.csproj -c Release
```

Create or import the machine from Windows. Read the help first.

```sh
dotnet run --file tools/Wsl2/SetupWsl2.cs -- --help
```

The installer uses `ConfigureWsl2.sh`, `SetupWsl2.sh`, `VerifyWsl2.sh` and `SealWsl2.sh`.
Inside Linux, run a command in private display and D-Bus services as a normal user:

```sh
bash validation/RunLinuxSession.sh dotnet run tools/Build.cs -- verify
```

A test failure means the installer could accept something unsafe.

Creating a machine needs Windows with WSL2 and network access.
