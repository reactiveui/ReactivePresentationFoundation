# Keyframe markup dispatch

The Double, Point, Color, Object, String, Boolean, Char and Vector keyframe timelines now follow WPF's wrapper/core split. The explicit IAddChild.AddChild entry verifies mutation access, rejects null before calling the protected virtual method, and publishes a change afterward. This remains observable when a derived override performs no collection mutation. Frozen and foreign-thread writes fail before virtual dispatch.

IAddChild.AddText rejects null before virtual dispatch. The protected base AddText implementation rejects every text value with InvalidOperationException, including empty strings, whitespace and direct protected calls with null. The protected base AddChild implementation rejects a wrong type, including null, with ArgumentException. Derived classes can customize the protected methods while retaining the interface guards.

This corrects the earlier whitespace acceptance. Thirty-two parameterized regression cases exercise all eight families, covering null dispatch, frozen/thread guards, change publication and direct protected-core exception types. The implementation follows the [official generated timeline](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Animation/Generated/DoubleAnimationUsingKeyFrames.cs).
