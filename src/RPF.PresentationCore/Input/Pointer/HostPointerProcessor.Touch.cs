// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Input;

namespace RPF.Presentation.Input;

/// <summary>The touch events and the promotion to the mouse that touch contacts produce.</summary>
public sealed partial class HostPointerProcessor
{
    /// <summary>Identifies a mouse input a contact is promoted to.</summary>
    private enum Promotion
    {
        /// <summary>The mouse moves.</summary>
        Move,

        /// <summary>The left mouse button goes down.</summary>
        Down,

        /// <summary>The left mouse button goes up.</summary>
        Up,

        /// <summary>The mouse gesture is cancelled.</summary>
        Cancel,

        /// <summary>The mouse leaves the window.</summary>
        Leave,
    }

    /// <summary>Checks whether a touch contact is promoted to the mouse: it must be the primary contact and no manipulation or handler may have claimed it.</summary>
    /// <param name="touch">The touch device.</param>
    /// <returns>Whether the contact is promoted to the mouse.</returns>
    private static bool CanPromote(HostTouchDevice touch) => touch.IsPrimary && touch.PromotingToOther && !touch.MousePromotionSuspended;

    /// <summary>Ends the touch device and the stylus state of a contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="timestamp">The time the contact ended.</param>
    private static void EndTouch(PointerContact contact, int timestamp)
    {
        var stylus = contact.Stylus;
        contact.Touch!.End();
        contact.TouchReported = false;
        stylus.ChangeCapture(null, CaptureMode.None, timestamp);
        stylus.ChangeOver(null, timestamp);
        UpdatePlugInEnterLeave(contact, timestamp, null);
        stylus.SetRange(false);
        _ = stylus.SetButton(StylusPointPropertyIds.TipButton, false);
    }

    /// <summary>Reports the press of a touch contact when no handler handled the stylus press, and promotes it to a manipulation or to the mouse.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    /// <param name="stylusHandled">Whether a handler handled the stylus down.</param>
    private void TouchDown(PointerContact contact, in HostPointerReport report, bool stylusHandled)
    {
        var touch = contact.Touch!;
        if (stylusHandled)
        {
            return;
        }

        touch.Begin();
        contact.TouchReported = true;
        if (touch.Down())
        {
            return;
        }

        if (!CanPromote(touch))
        {
            return;
        }

        PromoteDown(contact, report.Position);
    }

    /// <summary>Reports the motion of a touch contact when no handler handled the stylus move.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    /// <param name="stylusHandled">Whether a handler handled the stylus move.</param>
    private void TouchMove(PointerContact contact, in HostPointerReport report, bool stylusHandled)
    {
        var touch = contact.Touch!;
        if (stylusHandled || !contact.TouchReported)
        {
            return;
        }

        var handled = touch.Move();
        if (handled || !contact.MouseDown || !CanPromote(touch))
        {
            return;
        }

        PromoteMove(contact, report.Position);
    }

    /// <summary>Reports the release of a touch contact when no handler handled the stylus release, and ends the contact.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="report">The report.</param>
    /// <param name="stylusHandled">Whether a handler handled the stylus up.</param>
    private void TouchUp(PointerContact contact, in HostPointerReport report, bool stylusHandled)
    {
        var touch = contact.Touch!;
        if (contact.TouchReported && !stylusHandled)
        {
            _ = touch.Up();
        }

        if (contact.MouseDown)
        {
            PromoteUp(contact, report.Position);
        }

        EndTouch(contact, report.Timestamp);
    }

    /// <summary>Hands a touch contact back to the mouse promotion after the manipulation it was part of was cancelled, as the mouse press the manipulation held back.</summary>
    /// <param name="contact">The contact.</param>
    private void OnManipulationCancelled(PointerContact contact)
    {
        var touch = contact.Touch!;
        if (contact.MouseDown || !touch.IsDown || !CanPromote(touch))
        {
            return;
        }

        PromoteDown(contact, contact.Stylus.RootPosition);
    }

    /// <summary>Forgets a touch contact that ended and removes its stylus device.</summary>
    /// <param name="contact">The contact.</param>
    private void FinishTouch(PointerContact contact)
    {
        _ = _contacts.Remove((HostPointerDevice.Touch, contact.Stylus.Id));
        StylusInputRegistry.RemoveDevice(contact.Stylus);
    }

    /// <summary>Promotes the motion of a contact to the mouse.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="position">The position relative to the root element.</param>
    private void PromoteMove(PointerContact contact, Point position) => Promote(contact, Promotion.Move, position);

    /// <summary>Promotes the press of a contact to the mouse.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="position">The position relative to the root element.</param>
    private void PromoteDown(PointerContact contact, Point position)
    {
        if (_promotion is null)
        {
            return;
        }

        contact.MouseDown = true;
        contact.PromotedButton = contact.BarrelAtDown ? MouseButton.Right : MouseButton.Left;
        Promote(contact, Promotion.Down, position);
    }

    /// <summary>Promotes the release of a contact to the mouse.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="position">The position relative to the root element.</param>
    private void PromoteUp(PointerContact contact, Point position)
    {
        contact.MouseDown = false;
        Promote(contact, Promotion.Up, position);
    }

    /// <summary>Promotes the cancellation of a contact to the mouse.</summary>
    /// <param name="contact">The contact.</param>
    private void PromoteCancel(PointerContact contact)
    {
        contact.MouseDown = false;
        Promote(contact, Promotion.Cancel, default);
    }

    /// <summary>Promotes the departure of a pen to the mouse.</summary>
    /// <param name="contact">The contact.</param>
    private void PromoteLeave(PointerContact contact) => Promote(contact, Promotion.Leave, default);

    /// <summary>Hands an input to the mouse promotion, with the stylus of the contact reported on the mouse events that result.</summary>
    /// <param name="contact">The contact.</param>
    /// <param name="kind">The mouse input.</param>
    /// <param name="position">The position relative to the root element.</param>
    private void Promote(PointerContact contact, Promotion kind, Point position)
    {
        if (_promotion is null)
        {
            return;
        }

        var previous = StylusPromotion.Enter(contact.Stylus);
        try
        {
            if (kind == Promotion.Move)
            {
                _promotion.MouseMove(position);
            }
            else if (kind == Promotion.Down)
            {
                _promotion.MouseDown(position, contact.PromotedButton);
            }
            else if (kind == Promotion.Up)
            {
                _promotion.MouseUp(position, contact.PromotedButton);
            }
            else if (kind == Promotion.Cancel)
            {
                _promotion.MouseCancel();
            }
            else
            {
                _promotion.MouseLeave();
            }
        }
        finally
        {
            StylusPromotion.Exit(previous);
        }

        contact.Stylus.SyncCaptureFromMouse(Environment.TickCount);
    }
}
