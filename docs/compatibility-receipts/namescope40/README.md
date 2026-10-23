# NameScope metadata and identifier contract

This receipt records the NameScope metadata and name registration behavior aligned with Windows Presentation Foundation (WPF) at commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

The compatibility evidence is from `src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/NameScope.cs`, `src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/RuntimeIdentifierPropertyAttribute.cs`, and `src/Microsoft.DotNet.Wpf/src/WindowsBase/Resources/Strings.resx` in the pinned WPF repository. The source is licensed to the .NET Foundation under the MIT License. The local `NameScope` carries the `PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35` forwarding identity, and `GetNameScope` has `DesignerSerializationVisibility.Hidden` metadata.

`RegisterName` and `UnregisterName` check null arguments first. Empty names fail with `Name cannot be an empty string.` Invalid identifiers fail with `'{0}' name is not valid for identifier.` Duplicate registrations to a different object fail with `Cannot register duplicate Name '{0}' in this scope.` Re-registering the identical object is idempotent. Unregistering an absent name fails with `'{0}' Name is not found.` These `ArgumentException` cases have no `ParamName`. Null-name lookup continues to return null.

The identifier grammar follows WPF `NameValidationHelper.IsValidIdentifierName`: the first UTF-16 code unit must be in Unicode categories Lu, Ll, Lt, Lo, or Nl, or be `_`; each later code unit may additionally be Mn, Mc, Lm, or Nd. In particular, Lm is allowed after the first character but cannot start a name.

The dictionary interface members (`Add`, `Remove`, `Contains`, `CopyTo`, `Keys`, `Values`, and enumeration) have not been reconciled in this section. Their compatibility differences remain pending a separate receipt and implementation section.
