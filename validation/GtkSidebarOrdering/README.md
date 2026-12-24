# GtkSidebarOrdering

Tests a model for ordering application places in the GTK file chooser sidebar.
The model groups them after other computer rows, in registration order. It does not use RPF code.

## Run it

```sh
dotnet run --project validation/GtkSidebarOrdering/GtkSidebarOrdering.csproj
```

A failure means the model moves a row that belongs to the system, or loses the registration order.

A row belongs to the application only when the host registered it.
A matching label or URI is not enough.
