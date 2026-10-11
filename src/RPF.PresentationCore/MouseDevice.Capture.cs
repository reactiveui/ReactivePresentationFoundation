// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Tracks explicit capture independently of the implicit gesture of a native window.</summary>
public abstract partial class MouseDevice
{
    /// <summary>Stores the source currently reporting mouse input, independently of the element's current tree.</summary>
    private PresentationSource _activeCaptureSource;

    /// <summary>Records whether a provider has started reporting source-aware input.</summary>
    private bool _providerSourceTrackingStarted;

    /// <summary>Stores the provider that acquired the current explicit capture.</summary>
    private IMouseCaptureProvider _captureProvider;

    /// <summary>Stores the source associated with the provider that acquired capture.</summary>
    private PresentationSource _providerCaptureSource;

    /// <summary>Retains reverse-inherited capture flags even after the owner leaves its original tree.</summary>
    private List<DependencyObject> _providerCaptureChain = [];

    /// <summary>Coalesces owner eligibility and tree changes at input priority.</summary>
    private DispatcherOperation _providerCaptureReevaluation;

    /// <summary>Hides the former owner while native acquisition can synchronously report input.</summary>
    private bool _providerCaptureInProgress;

    /// <summary>Identifies changes in provider capture during a host's synchronous release call.</summary>
    private ulong _providerCaptureVersion;

    /// <summary>Gets the current provider capture version for source adapters completing native release.</summary>
    internal ulong ProviderCaptureVersion => _providerCaptureVersion;

    /// <summary>Registers the source currently reporting native mouse input.</summary>
    /// <param name="source">The reporting source.</param>
    internal void ActivateCaptureSource(PresentationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.VerifyAccess();
        if (source.MouseCaptureProvider is null || source.IsDisposed || ReferenceEquals(source, _activeCaptureSource))
        {
            return;
        }

        _providerSourceTrackingStarted = true;
        _activeCaptureSource = source;
        ScheduleProviderCaptureReevaluation();
    }

    /// <summary>Retires input only when the deactivating source is still the active one.</summary>
    /// <param name="source">The source reporting deactivation.</param>
    internal void DeactivateCaptureSource(PresentationSource source)
    {
        source.VerifyAccess();
        if (!ReferenceEquals(source, _activeCaptureSource))
        {
            return;
        }

        _activeCaptureSource = null;
        ChangeProviderCapture(null, null, null, CaptureMode.None);
    }

    /// <summary>Accepts a native loss only from the source and provider still owning capture.</summary>
    /// <param name="source">The reporting source.</param>
    /// <param name="provider">The reporting provider.</param>
    /// <param name="expectedVersion">The version completing an explicit release, or null for an unsolicited native loss.</param>
    internal void CancelProviderCapture(PresentationSource source, IMouseCaptureProvider provider, ulong? expectedVersion = null)
    {
        source.VerifyAccess();
        if (!ReferenceEquals(source, _providerCaptureSource) || !ReferenceEquals(provider, _captureProvider) || !IsCurrentProviderLoss(source, expectedVersion))
        {
            return;
        }

        ChangeProviderCapture(null, null, null, CaptureMode.None);
    }

    /// <summary>Retires only the capture still owned by a source being removed.</summary>
    /// <param name="source">The retiring source.</param>
    /// <param name="provider">Its saved provider identity.</param>
    internal void RetireCaptureProvider(PresentationSource source, IMouseCaptureProvider provider)
    {
        source.VerifyAccess();
        if (!ReferenceEquals(source, _providerCaptureSource) || !ReferenceEquals(provider, _captureProvider))
        {
            return;
        }

        ChangeProviderCapture(null, null, null, CaptureMode.None);
    }

    /// <summary>Queues reevaluation of the current capture, which is released when its owner is no longer eligible.</summary>
    internal void ScheduleProviderCaptureReevaluation()
    {
        if (_providerCaptureReevaluation?.Status == DispatcherOperationStatus.Pending || _captured is not DependencyObject owner)
        {
            return;
        }

        _providerCaptureReevaluation = owner.Dispatcher.BeginInvoke(ReevaluateProviderCapture, DispatcherPriority.Input);
    }

    /// <summary>Restores portable source tracking when input moves to a host without a provider.</summary>
    /// <param name="host">The host of the newly recorded pointer input.</param>
    private void RecordPortableCaptureSource(UIElement host)
    {
        if (!_providerSourceTrackingStarted || _captureProvider is not null || PresentationSource.FromVisual(host)?.MouseCaptureProvider is not null)
        {
            return;
        }

        _providerSourceTrackingStarted = false;
        _activeCaptureSource = null;
    }

    /// <summary>Handles provider-backed capture while allowing existing portable hosts to keep their behavior.</summary>
    /// <param name="element">The requested owner, or null to release capture.</param>
    /// <param name="mode">The requested capture mode.</param>
    /// <param name="result">The provider capture result.</param>
    /// <returns>Whether the request belongs to the provider path.</returns>
    private bool TryProviderCapture(IInputElement element, CaptureMode mode, out bool result)
    {
        result = false;
        element = mode == CaptureMode.None ? null : element;
        if (element is null)
        {
            return TryReleaseProviderCapture(out result);
        }

        var visual = ContainingCaptureVisual(element);
        var source = visual is null ? null : PresentationSource.FromVisual(visual);
        if (source is null || source.MouseCaptureProvider is not { } provider)
        {
            // Once a native provider owns capture, a disconnected element cannot replace it.
            return MustUseProviderCapture(source);
        }

        if (mode is not (CaptureMode.None or CaptureMode.Element or CaptureMode.SubTree))
        {
            throw new System.ComponentModel.InvalidEnumArgumentException("captureMode", (int)mode, typeof(CaptureMode));
        }

        ((DependencyObject)element).VerifyAccess();
        result = AcquireProviderCapture(element, mode, source, provider);
        return true;
    }

    /// <summary>Keeps a provider-backed capture request from falling back to disconnected portable capture.</summary>
    /// <param name="source">The requested owner's source, if any.</param>
    /// <returns>Whether native capture owns the request.</returns>
    private bool MustUseProviderCapture(PresentationSource source) =>
        _captureProvider is not null || (source is null && _providerSourceTrackingStarted);

    /// <summary>Separates a requested release completion from an unsolicited source-qualified native loss.</summary>
    /// <param name="source">The provider source.</param>
    /// <param name="expectedVersion">The requested release version, if supplied.</param>
    /// <returns>Whether this report still owns the operation it completes.</returns>
    private bool IsCurrentProviderLoss(PresentationSource source, ulong? expectedVersion) =>
        expectedVersion.HasValue ? expectedVersion.Value == _providerCaptureVersion : ReferenceEquals(source, _activeCaptureSource);

    /// <summary>Requests native release from the provider retaining its source-qualified loss report.</summary>
    /// <param name="result">Whether the provider accepted release.</param>
    /// <returns>Whether native capture is present.</returns>
    private bool TryReleaseProviderCapture(out bool result)
    {
        result = false;
        if (_captureProvider is null)
        {
            return false;
        }

        _captureProvider.ReleaseMouseCapture();
        result = true;
        return true;
    }

    /// <summary>Acquires native capture before publishing the owner.</summary>
    /// <param name="element">The proposed owner.</param>
    /// <param name="mode">The capture mode.</param>
    /// <param name="source">The owner's source.</param>
    /// <param name="provider">Its native provider.</param>
    /// <returns>Whether acquisition succeeded.</returns>
    private bool AcquireProviderCapture(IInputElement element, CaptureMode mode, PresentationSource source, IMouseCaptureProvider provider)
    {
        if (source.IsDisposed || !CanAcquireProviderCapture(element))
        {
            return false;
        }

        bool acquired;
        var previousInProgress = _providerCaptureInProgress;
        try
        {
            _providerCaptureInProgress = true;
            acquired = provider.CaptureMouse();
        }
        finally
        {
            _providerCaptureInProgress = previousInProgress;
        }

        if (!acquired)
        {
            return false;
        }

        _providerSourceTrackingStarted = true;
        _providerCaptureVersion = unchecked(_providerCaptureVersion + 1);
        ChangeProviderCapture(element, source, provider, mode);
        return true;
    }

    /// <summary>Updates provider provenance and flags before publishing capture events.</summary>
    /// <param name="owner">The new owner.</param>
    /// <param name="source">Its provider source.</param>
    /// <param name="provider">The native provider.</param>
    /// <param name="mode">The capture mode.</param>
    private void ChangeProviderCapture(IInputElement owner, PresentationSource source, IMouseCaptureProvider provider, CaptureMode mode)
    {
        if (ReferenceEquals(owner, _captured))
        {
            // WPF retains the same owner's mode and events. RPF's owner-safe native
            // release also needs the provider that actually completed this acquisition.
            _providerCaptureSource = source;
            _captureProvider = provider;
            return;
        }

        var previous = _captured;
        var previousChain = _captureProvider is null ? ProviderCaptureChain(previous) : _providerCaptureChain;
        ObserveProviderCapture(previous, false);
        _captured = owner;
        _providerCaptureVersion = unchecked(_providerCaptureVersion + 1);
        _providerCaptureSource = source;
        _captureProvider = provider;
        CaptureMode = owner is null ? CaptureMode.None : mode;
        ObserveProviderCapture(owner, true);
        UpdateProviderCaptureFlags(previousChain);
        SetCaptured(previous, false);
        SetCaptured(_captured, true);
        RaiseCaptureEvent(previous, Mouse.LostMouseCaptureEvent);
        RaiseCaptureEvent(_captured, Mouse.GotMouseCaptureEvent);
        SynchronizeOver();
    }

    /// <summary>Refreshes reverse-inherited flags using the retained previous tree.</summary>
    /// <param name="previousChain">The tree whose flags were last published.</param>
    private void UpdateProviderCaptureFlags(List<DependencyObject> previousChain)
    {
        var currentChain = ProviderCaptureChain(_captured);
        _providerCaptureChain = currentChain;
        foreach (var ancestor in previousChain)
        {
            if (!currentChain.Contains(ancestor))
            {
                SetProviderCaptureWithin(ancestor, false);
            }
        }

        foreach (var ancestor in currentChain)
        {
            if (!previousChain.Contains(ancestor))
            {
                SetProviderCaptureWithin(ancestor, true);
            }
        }
    }

    /// <summary>Tracks changes on the explicit owner rather than the implicit press target.</summary>
    /// <param name="owner">The owner to observe.</param>
    /// <param name="subscribe">Whether to subscribe rather than unsubscribe.</param>
    private void ObserveProviderCapture(IInputElement owner, bool subscribe)
    {
        if (owner is UIElement visual)
        {
            if (subscribe)
            {
                visual.IsEnabledChanged += OnProviderCaptureEligibilityChanged;
                visual.IsVisibleChanged += OnProviderCaptureEligibilityChanged;
                visual.IsHitTestVisibleChanged += OnProviderCaptureEligibilityChanged;
            }
            else
            {
                visual.IsEnabledChanged -= OnProviderCaptureEligibilityChanged;
                visual.IsVisibleChanged -= OnProviderCaptureEligibilityChanged;
                visual.IsHitTestVisibleChanged -= OnProviderCaptureEligibilityChanged;
            }
        }
        else if (owner is ContentElement content)
        {
            if (subscribe)
            {
                content.IsEnabledChanged += OnProviderCaptureEligibilityChanged;
            }
            else
            {
                content.IsEnabledChanged -= OnProviderCaptureEligibilityChanged;
            }
        }
        else if (owner is UIElement3D visual3D)
        {
            if (subscribe)
            {
                visual3D.IsEnabledChanged += OnProviderCaptureEligibilityChanged;
                visual3D.IsVisibleChanged += OnProviderCaptureEligibilityChanged;
                visual3D.IsHitTestVisibleChanged += OnProviderCaptureEligibilityChanged;
            }
            else
            {
                visual3D.IsEnabledChanged -= OnProviderCaptureEligibilityChanged;
                visual3D.IsVisibleChanged -= OnProviderCaptureEligibilityChanged;
                visual3D.IsHitTestVisibleChanged -= OnProviderCaptureEligibilityChanged;
            }
        }
    }

    /// <summary>Coalesces changes to the capture owner's effective eligibility.</summary>
    /// <param name="sender">The changed owner.</param>
    /// <param name="args">The committed property change.</param>
    private void OnProviderCaptureEligibilityChanged(object sender, DependencyPropertyChangedEventArgs args) => ScheduleProviderCaptureReevaluation();

    /// <summary>Checks the current owner against the current active source after tree changes settle.</summary>
    private void ReevaluateProviderCapture()
    {
        _providerCaptureReevaluation = null;
        if (_captured is null)
        {
            return;
        }

        if (!IsCurrentProviderCaptureEligible())
        {
            _ = Capture(null);
        }

        if (_captured is null)
        {
            return;
        }

        UpdateProviderCaptureFlags(_providerCaptureChain);
    }

    /// <summary>Checks the current owner's effective state and active presentation source.</summary>
    /// <returns>Whether queued reevaluation can retain capture.</returns>
    private bool IsCurrentProviderCaptureEligible()
    {
        var visual = ContainingCaptureVisual(_captured);
        var source = visual is null ? null : PresentationSource.FromVisual(visual);
        if (source?.IsDisposed != false || (_captureProvider is not null && !ReferenceEquals(source, _activeCaptureSource)) || !CanAcquireProviderCapture(_captured))
        {
            return false;
        }

        return _captured switch
        {
            UIElement element => element.IsHitTestVisible,
            UIElement3D element => element.IsHitTestVisible,
            _ => true,
        };
    }
}

#nullable restore annotations
