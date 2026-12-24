# DocumentAot

Checks page breaking for inline `FixedDocument` and `FixedDocumentSequence` objects.
It also checks serializer descriptor metadata. It does not load XAML or external documents.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

```sh
dotnet test --project validation/DocumentAot/DocumentAot.csproj -c Release -p:PublishAot=false
dotnet publish validation/DocumentAot/DocumentAot.csproj -c Release -r win-x64 -o artifacts/DocumentAot
```

Then run `artifacts/DocumentAot/DocumentAot.exe`. The solution test run does not include this project.

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

Native publishing for `win-x64` needs a Windows host.
