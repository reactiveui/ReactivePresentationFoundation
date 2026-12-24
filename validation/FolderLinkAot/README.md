# FolderLinkAot

Checks folder dialog file system code, such as links, known folders, custom places and recent items.
Some cases run only on one platform. Some need an opt-in environment variable such as `RPF_GTK_RECENT_LAUNCH_TESTS=1`.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/FolderLinkAot/FolderLinkAot.csproj -c Release -r linux-x64 -o artifacts/FolderLinkAot
artifacts/FolderLinkAot/FolderLinkAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
