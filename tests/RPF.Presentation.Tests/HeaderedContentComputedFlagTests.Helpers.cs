// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Uses only the same own RPF callbacks as the frozen two-row AppGuard diagnostic.</summary>
public sealed partial class HeaderedContentComputedFlagTests
{
    /// <summary>Arms reentry before base Header notification computes its read-only flag.</summary>
    /// <param name="fromGetter">Whether reentry uses the optional getter rather than mutation verifier.</param>
    private sealed class GuardOwner(bool fromGetter) : HeaderedContentControl
    {
        /// <summary>Retains the expected outer argument solely during this finite test.</summary>
        private object? _outerHeader;

        /// <summary>Marks the one pending optional callback.</summary>
        private bool _armed;

        /// <summary>Distinguishes warmup from the independently counted operation.</summary>
        private bool _started;

        /// <summary>Gets the number of actual one-shot reentries.</summary>
        internal int GuardCalls { get; private set; }

        /// <summary>Gets any exact nested error instead of masking it.</summary>
        internal Exception? NestedError { get; private set; }

        /// <summary>Gets whether accepted nested Header storage is null before its caller resumes.</summary>
        internal bool NestedHeaderNull { get; private set; }

        /// <summary>Gets the nested flag before the outer prephase callback returns.</summary>
        internal bool NestedHasHeader { get; private set; }

        /// <summary>Gets real Header notification entries.</summary>
        internal int HeaderNotifications { get; private set; }

        /// <summary>Gets real Header public Begin entries.</summary>
        internal int HeaderBegins { get; private set; }

        /// <summary>Gets real Header public End entries.</summary>
        internal int HeaderEnds { get; private set; }

        /// <summary>Gets real HasHeader public Begin entries.</summary>
        internal int FlagBegins { get; private set; }

        /// <summary>Gets real HasHeader public End entries.</summary>
        internal int FlagEnds { get; private set; }

        /// <summary>Gets original public hook arguments in delivery order.</summary>
        internal List<(object? OldValue, object? NewValue)> Hooks { get; } = [];

        /// <summary>Gets callback entry/exit ordering independently from final state.</summary>
        internal List<string> Trace { get; } = [];

        /// <summary>Starts a finite transition after ordinary initial layout.</summary>
        /// <param name="outerHeader">The exact original outer value used to identify its event.</param>
        internal void Start(object outerHeader)
        {
            _outerHeader = outerHeader;
            _started = true;
        }

        /// <summary>Disables optional callbacks before observing final state.</summary>
        internal void Disarm() => _armed = false;

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (_started && ReferenceEquals(e.Property, HeaderProperty))
            {
                HeaderNotifications++;
                var outer = ReferenceEquals(e.NewValue, _outerHeader);
                Trace.Add(outer ? "outer-notify" : "nested-notify");
                if (GuardCalls == 0 && outer)
                {
                    _armed = true;
                }
            }

            base.OnPropertyChanged(e);
        }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            if (fromGetter || !_armed)
            {
                return;
            }

            Reenter();
        }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (fromGetter && _armed && ReferenceEquals(dp, HasHeaderProperty))
            {
                Reenter();
            }

            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            if (_started)
            {
                if (ReferenceEquals(args.Property, HeaderProperty))
                {
                    HeaderBegins++;
                }
                else if (ReferenceEquals(args.Property, HasHeaderProperty))
                {
                    FlagBegins++;
                }
            }

            return base.BeginPropertyChange(args);
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            if (_started)
            {
                if (ReferenceEquals(args.Property, HeaderProperty))
                {
                    HeaderEnds++;
                }
                else if (ReferenceEquals(args.Property, HasHeaderProperty))
                {
                    FlagEnds++;
                }
            }

            base.EndPropertyChange(args, state);
        }

        /// <inheritdoc/>
        protected override void OnHeaderChanged(object? oldHeader, object? newHeader)
        {
            var outer = ReferenceEquals(newHeader, _outerHeader);
            if (_started)
            {
                Hooks.Add((oldHeader, newHeader));
                Trace.Add(outer ? "outer-hook-enter" : "nested-hook-enter");
            }

            base.OnHeaderChanged(oldHeader, newHeader);
            if (!_started)
            {
                return;
            }

            Trace.Add(outer ? "outer-hook-exit" : "nested-hook-exit");
        }

        /// <summary>Accepts a real nested Header clearing once, recording current storage before continuation.</summary>
        private void Reenter()
        {
            _armed = false;
            GuardCalls++;
            Trace.Add("guard-enter");
            try
            {
                Header = null;
            }
            catch (Exception error)
            {
                NestedError = error;
            }

            NestedHeaderNull = base.GetValueCore(HeaderProperty) is null;
            NestedHasHeader = (bool)base.GetValueCore(HasHeaderProperty)!;
            Trace.Add("guard-exit");
        }
    }
}
