// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides opt-in native popup policy and independent child sessions.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>Identifies the explicit native popup policy.</summary>
    private static readonly ReactiveProperty<bool> AllowNewWindowsProperty = new(nameof(AllowNewWindows), false);

    /// <summary>Identifies engine-requested view closure.</summary>
    private static readonly ReactiveProperty<bool> IsClosedProperty = new(nameof(IsClosed), false);

    /// <summary>Tracks sessions using the optional engine popup capability.</summary>
    private bool _popupCapabilityEnabled;

    /// <summary>Initializes a new instance of the <see cref="ServoBrowserSession"/> class from an owned child handle.</summary>
    /// <param name="handle">The independently registered native child.</param>
    /// <param name="timeProvider">The parent's monotonic owner-loop clock.</param>
    private ServoBrowserSession(ulong handle, TimeProvider timeProvider)
    {
        _handle = handle;
        _timeProvider = timeProvider;
        _popupCapabilityEnabled = true;
    }

    /// <summary>Gets or sets whether this view accepts up to sixteen unadopted native child windows.</summary>
    /// <remarks>Acceptance is synchronous in the engine. Adopt accepted views with TryTakePopup; disabling affects subsequent requests.</remarks>
    public bool AllowNewWindows
    {
        get => _properties.GetValue(AllowNewWindowsProperty);
        set
        {
            VerifyAvailable();
            ThrowIfFailed(NativeMethods.PopupEnable(_handle, value ? 1U : 0U));
            _popupCapabilityEnabled = true;
            _properties.SetValue(AllowNewWindowsProperty, value);
        }
    }

    /// <summary>Gets whether a native close request has been observed by Pump.</summary>
    public bool IsClosed => _properties.GetValue(IsClosedProperty);

    /// <summary>Gets the popup policy followed by owner-thread changes.</summary>
    public IObservable<bool> NewWindowPolicies => _properties.ObserveValue(AllowNewWindowsProperty);

    /// <summary>Gets the engine closure state followed by owner-thread changes.</summary>
    public IObservable<bool> ClosedStates => _properties.ObserveValue(IsClosedProperty);

    /// <summary>Adopts the next accepted child without replacing its document or native security context.</summary>
    /// <param name="width">The physical viewport width, between 1 and 4096.</param>
    /// <param name="height">The physical viewport height, between 1 and 4096.</param>
    /// <param name="child">Receives the child session, which the caller must dispose on this thread.</param>
    /// <returns>True when a child is transferred; false when none is pending.</returns>
    public bool TryTakePopup(int width, int height, [NotNullWhen(true)] out ServoBrowserSession? child)
    {
        ValidateDimension(width, nameof(width));
        ValidateDimension(height, nameof(height));
        VerifyAvailable();
        var status = NativeMethods.PopupTake(_handle, (uint)width, (uint)height, out var handle);
        ThrowIfFailed(status);
        if (status == 0 && handle == 0)
        {
            child = null;
            return false;
        }

        if (status != 1 || handle == 0)
        {
            throw new InvalidDataException("The adapter returned an invalid popup transfer.");
        }

        child = new(handle, _timeProvider);
        return true;
    }

    /// <summary>Observes native closure before routing a queued input event.</summary>
    /// <returns>Whether the native view has closed.</returns>
    internal bool RefreshPopupClosure()
    {
        VerifyAvailable();
        UpdatePopupClosure();
        return IsClosed;
    }

    /// <summary>Publishes closure only for sessions that enabled the optional popup capability.</summary>
    private void UpdatePopupClosure()
    {
        if (!_popupCapabilityEnabled || IsClosed)
        {
            return;
        }

        var status = NativeMethods.IsClosed(_handle);
        ThrowIfFailed(status);
        if (status is not 0 and not 1)
        {
            throw new InvalidDataException("The adapter returned an invalid closure state.");
        }

        if (status == 1)
        {
            CloseScripts();
        }

        _properties.SetValue(IsClosedProperty, status == 1);
    }
}
