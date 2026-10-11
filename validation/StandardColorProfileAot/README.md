# Standard color profile Native AOT fixture

This fixture links the production fallback-profile builder, matrix-profile parser,
and focused TUnit tests. It verifies that those components can be published and
executed with Native AOT; it does not establish Native AOT support for the full
presentation framework or bitmap color conversion.

For example, on Linux x64:

```sh
dotnet publish validation/StandardColorProfileAot -c Release -r linux-x64
validation/StandardColorProfileAot/bin/Release/net10.0/linux-x64/publish/StandardColorProfileAot
```

The Windows color-management assertion runs only on Windows. On Linux the tests
verify the generated profile structure and managed sRGB conversion.
