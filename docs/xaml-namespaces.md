# XAML namespace declarations and resolver services

RPF supplies the open `System.Xaml.NamespaceDeclaration` class and the `IXamlNamespaceResolver` service contract with WPF constructor, property and method signatures. Existing WPF source can retain named arguments, nullable forwarding and derivation when selecting the RPF SDK.

`new NamespaceDeclaration(ns, prefix)` retains both inputs, including null and empty strings. Its two properties are read-only. Equality and hashing remain inherited from `Object`, so different instances with equal text remain different objects. The object has no dispatcher ownership, cache, event subscriptions or global registration.

`IXamlNamespaceResolver` exposes `GetNamespace(string prefix)` and `GetNamespacePrefixes()`. A user-owned `IServiceProvider` can publish the interface to markup extensions and converters. The example in [the shared validation caller](../validation/XamlNamespaces/Shared/Calls.cs) snapshots real `XmlReader` namespace scopes and demonstrates nested prefix shadowing, declaration enumeration, unknown prefixes and an unavailable service. Lookup policy belongs to the provider. This addition does not install an automatic framework namespace provider or general XAML reader.

The constructor's edge behavior was checked through public APIs of the signed Microsoft System.Xaml 10.0.13 runtime assembly on Linux CoreCLR 10.0.12 with ReadyToRun disabled. All nine null/empty/ordinary string combinations retained their inputs; inherited equality also matched. No Microsoft method bodies or private fields were inspected. These managed observations await a native Windows replay; they do not establish unrelated TypeExtension behavior.

[Validation evidence](validation/xaml-namespaces/README.md) records source compatibility, exact public metadata, unchanged existing implementations and the composed regression run. The reusable public oracle source is included, without Microsoft runtime or package binaries. The signature verification succeeded with eight warnings about unavailable revocation checks; revocation verification is not claimed.
