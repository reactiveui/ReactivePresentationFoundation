# XAML object source information validation

Linux, net10.0, SDK 11.0.100-rc.2.26504.105. Reference WPF 10.0.13;
source dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

The strict integrated build passed with zero warnings/errors. Declaration and
nullable caller comparisons of XamlObjectEventArgs have no scoped missing/extra
members. These comparisons exclude complete attributes and assembly identity.

Three focused tests cover public constructor defaults/null rejection, private
setters, source coordinates at the saved StartObject rather than the later
construction member, source URI fallback and reader base-URI precedence. Nine
existing runtime XAML tests and one mapper-based parsing test also pass.

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/XamlObjectSourceInfoTests/*' --progress off --no-ansi
```
