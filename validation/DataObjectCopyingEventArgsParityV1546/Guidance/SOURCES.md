# Canonical guidance

Full, unmodified files from dotnet/wpf v10.0.0; the event-args source also declares the copying delegate.

| Retained file | Canonical URL | SHA-256 |
| --- | --- | --- |
| DataObjectCopyingEventArgs.cs.txt | https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DataObjectCopyingEventArgs.cs | 5b239212e51dcf86fe7d47deafca314b09c0e76f5e71059abba203eda2074e0c |
| LICENSE.TXT | https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT | ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b |

Canonical source requires a sealed class, public IDataObject/bool constructor, null validation after base construction, get-only payload, mutable private field, and protected override using a strict delegate cast. Null delegates therefore throw NullReferenceException; incompatible delegate types throw InvalidCastException. Handler failures propagate unchanged.
