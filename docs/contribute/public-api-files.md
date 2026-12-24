# The public API files

Each library under `src/` records its public API in a text file. The public API is every type and member that an application can use. The build compares the code with the file and reports any difference.

These files have two jobs. They stop a public member from changing by accident. They also give you one place to look up the exact name and shape of a member.

## Find the file

Each library has one file for each target framework:

```text
src/RPF.Core/PublicAPI/net10.0/PublicAPI.txt
src/RPF.Core/PublicAPI/net11.0/PublicAPI.txt
```

## Update the file after a planned change

When you add or change a public member on purpose, update the file in the same commit. This command rewrites the file for one project and one target framework:

```sh
dotnet format analyzers src/RPF.Core/RPF.Core.csproj -f net11.0 --include-generated --diagnostics PAS0001 PAS0002 PAS0003 PAS0004 --severity info
```

Then:

1. Run the command again for each other target framework of the project.
2. Build the project to confirm the file and the code agree.
3. Read the difference in the file. Confirm it shows only the change you meant to make.

## Match WPF exactly

A member that WPF has must keep WPF's name, parameters and return type. A member that only RPF has must add to the API. It must not change or replace a WPF member.

These files record RPF's own API. The [missing WPF API](missing-api-by-assembly.md) page records what WPF has that RPF still lacks.
