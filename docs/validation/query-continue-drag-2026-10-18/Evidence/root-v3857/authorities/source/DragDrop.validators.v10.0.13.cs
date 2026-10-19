// Exact relevant methods extracted from dotnet/wpf v10.0.13 DragDrop.cs.
internal static bool IsValidDragAction(DragAction dragAction)
{
    if (dragAction == DragAction.Continue ||
        dragAction == DragAction.Drop ||
        dragAction == DragAction.Cancel)
    {
        return true;
    }
    else
    {
        return false;
    }
}

internal static bool IsValidDragDropKeyStates(DragDropKeyStates dragDropKeyStates)
{
    int keyStatesAll;

    keyStatesAll = (int)(DragDropKeyStates.LeftMouseButton |
                         DragDropKeyStates.RightMouseButton |
                         DragDropKeyStates.ShiftKey |
                         DragDropKeyStates.ControlKey |
                         DragDropKeyStates.MiddleMouseButton |
                         DragDropKeyStates.AltKey);

    if (((int)dragDropKeyStates & ~keyStatesAll) != 0)
    {
        return false;
    }

    return true;
}
