# WpfPublicPlaceShutdown

Records what real WPF 11 does when dispatcher shutdown starts while `OpenFolderDialog` reads custom places.
The **dispatcher** is the queue that runs work on the user interface thread.

## Run it

```sh
dotnet test --project validation/WpfPublicPlaceShutdown/WpfPublicPlaceShutdown.csproj
```

Close the chooser with the unique title when it appears. The test then checks callback order and the result.

A failure means the expected order or result does not match real WPF.

You need an interactive Windows desktop with the .NET 11 Desktop runtime.
