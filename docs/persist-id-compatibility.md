# UIElement persistence identifier

`UIElement.PersistId` matches the public read-only `int` property in dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, including `DesignerSerializationVisibility.Hidden` and the exact obsolete message. The backing value starts at zero. The internal setter accepts every integer and neither accessor checks dispatcher access. The obsolete API is retained with a narrow compatibility analyzer suppression.

`PersistIdTests` checks metadata, default and boundary values, and access from another thread. This is scoped property compatibility; other UIElement APIs and compiled WPF assembly compatibility remain incomplete.