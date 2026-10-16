// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Reads owned script-dialog packets separately from normal notifications.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>The largest UTF-8 dialog packet or answer.</summary>
    private const int MaximumDialogBytes = 1_048_576;

    /// <summary>The maximum dialogs presented in one owner-loop batch.</summary>
    private const int MaximumPendingDialogs = 16;

    /// <summary>Identifies whether a managed dialog presenter is registered.</summary>
    private static readonly ReactiveProperty<bool> DialogHandlingEnabledProperty = new(nameof(DialogHandlingEnabled), false);

    /// <summary>The synchronous owner-thread presenter.</summary>
    private Func<RPF.Presentation.BrowserDialogRequest, RPF.Presentation.BrowserDialogResponse>? _dialogHandler;

    /// <summary>The accumulated monotonic time spent inside dialog presenters.</summary>
    private long _dialogPresentationTicks;

    /// <summary>Gets or sets the owner-thread presenter; null selects safe engine defaults.</summary>
    /// <remarks>The presenter must not navigate, pump, evaluate, or dispose this session. Exceptions cancel the current dialog before propagating.</remarks>
    public Func<RPF.Presentation.BrowserDialogRequest, RPF.Presentation.BrowserDialogResponse>? DialogHandler
    {
        get
        {
            _properties.VerifyAccess();
            return _dialogHandler;
        }

        set
        {
            VerifyAvailable();
            ThrowIfFailed(NativeMethods.DialogEnable(_handle, value is null ? 0U : 1U));
            _dialogHandler = value;
            _properties.SetValue(DialogHandlingEnabledProperty, value is not null);
        }
    }

    /// <summary>Gets whether an owner-thread dialog presenter is registered.</summary>
    public bool DialogHandlingEnabled => _properties.GetValue(DialogHandlingEnabledProperty);

    /// <summary>Gets the current dialog handling policy followed by owner-thread changes.</summary>
    public IObservable<bool> DialogHandlingStates => _properties.ObserveValue(DialogHandlingEnabledProperty);

    /// <summary>Parses the bounded engine packet without reflection-based serialization.</summary>
    /// <param name="bytes">The owned UTF-8 JSON packet.</param>
    /// <returns>The validated page request.</returns>
    internal static RPF.Presentation.BrowserDialogRequest ParseDialog(byte[] bytes)
    {
        using var document = JsonDocument.Parse(bytes);
        var root = document.RootElement;
        var kind = root.GetProperty("kind").GetInt32();
        if (kind is < (int)RPF.Presentation.BrowserDialogKind.Alert or > (int)RPF.Presentation.BrowserDialogKind.Prompt)
        {
            throw new InvalidDataException("Invalid dialog kind.");
        }

        return new(
            (RPF.Presentation.BrowserDialogKind)kind,
            root.GetProperty("message").GetString() ?? throw new InvalidDataException("Missing dialog message."),
            root.GetProperty("defaultValue").GetString() ?? throw new InvalidDataException("Missing prompt default."));
    }

    /// <summary>Retires old-document responders while preserving the registered presenter.</summary>
    private void CancelPendingDialogs()
    {
        if (_dialogHandler is null)
        {
            return;
        }

        ThrowIfFailed(NativeMethods.DialogEnable(_handle, 0));
        ThrowIfFailed(NativeMethods.DialogEnable(_handle, 1));
    }

    /// <summary>Dispatches bounded dialog requests while keeping normal notifications queued.</summary>
    private unsafe void DrainDialogs()
    {
        if (_dialogHandler is null)
        {
            return;
        }

        for (var index = 0; index < MaximumPendingDialogs; ++index)
        {
            var status = NativeMethods.DialogNext(_handle, out var request, (byte*)0, 0, out var required);
            if (status == 0)
            {
                return;
            }

            if (status != InsufficientBufferStatus || request == 0 || required is 0 or > MaximumDialogBytes)
            {
                ThrowIfFailed(status);
                throw new InvalidDataException("Invalid dialog packet.");
            }

            PresentDialog(request, required);
        }
    }

    /// <summary>Presents one request and always releases its native responder.</summary>
    /// <param name="request">The owned request identifier.</param>
    /// <param name="required">The validated packet size.</param>
    private unsafe void PresentDialog(ulong request, nuint required)
    {
        var response = default(RPF.Presentation.BrowserDialogResponse);
        byte[] text = [];
        try
        {
            var bytes = new byte[(int)required];
            fixed (byte* pointer = bytes)
            {
                ThrowIfFailed(NativeMethods.DialogNext(_handle, out var actualRequest, pointer, required, out var actualLength));
                if (actualRequest != request || actualLength != required)
                {
                    throw new InvalidDataException("Dialog packet changed while reading.");
                }
            }

            var candidate = InvokeDialogPresenter(ParseDialog(bytes));
            if (ScriptEncoding.GetByteCount(candidate.Text ?? string.Empty) > MaximumDialogBytes)
            {
                throw new ArgumentException("The dialog answer exceeds 1 MiB of UTF-8.");
            }

            text = ScriptEncoding.GetBytes(candidate.Text ?? string.Empty);
            response = candidate;
        }
        catch (Exception error)
        {
            try
            {
                ThrowIfFailed(NativeMethods.DialogRespond(_handle, request, 0, null, 0));
            }
            catch (Exception cleanup)
            {
                throw new AggregateException("Dialog presentation and native responder cleanup failed.", error, cleanup);
            }

            throw;
        }

        fixed (byte* pointer = text)
        {
            ThrowIfFailed(NativeMethods.DialogRespond(_handle, request, response.Accepted ? 1U : 0U, pointer, (nuint)text.Length));
        }
    }

    /// <summary>Measures presenter time separately from native script execution.</summary>
    /// <param name="request">The validated page dialog.</param>
    /// <returns>The presenter's response or safe cancellation.</returns>
    private RPF.Presentation.BrowserDialogResponse InvokeDialogPresenter(RPF.Presentation.BrowserDialogRequest request)
    {
        var started = _timeProvider.GetTimestamp();
        try
        {
            return _dialogHandler?.Invoke(request) ?? default;
        }
        finally
        {
            _dialogPresentationTicks += _timeProvider.GetTimestamp() - started;
        }
    }
}
