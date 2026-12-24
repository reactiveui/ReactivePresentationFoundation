# GtkShortcutFailure

Checks that the Linux code copies a GLib error message before it frees the error.

## Run it

```sh
dotnet test --project validation/GtkShortcutFailure/GtkShortcutFailure.csproj
```

A failure means an error is lost, freed twice or never freed.

You need the GLib library. The production assembly test runs only when `RPF_PRODUCTION_ASSEMBLY_TEST` is set.
