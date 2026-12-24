# WeakEventManagerAot

Checks that `WeakEventManager` subscribes by event name, delivers events and unsubscribes.

**Native AOT** compiles a program to native code before it runs. **TUnit** is the test framework.

## Run it

Run from the repository root.

```sh
dotnet publish validation/WeakEventManagerAot/WeakEventManagerAot.csproj -c Release -r linux-x64 -p:RPFEnableRuntimeRegistrationGenerator=false -o artifacts/WeakEventManagerAot
artifacts/WeakEventManagerAot/WeakEventManagerAot --progress off
```

A publish error means the code is not safe for Native AOT. A test failure means a behavior changed or is wrong.

You need Linux x64, the .NET SDK, and the native compiler tools that Native AOT needs.
