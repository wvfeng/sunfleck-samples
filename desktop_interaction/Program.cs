using Sunfleck;

bool test = args.Contains("--test");
using (var app = new App(Renderer.Software, test))
{
    app.LoadFleck(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "MainWindow.fleck")));
    Node Find(string id) => app.FindFleckNode(id);
    var window = app.CurrentWindow;
    var field = Find("draft");
    var pad = Find("pad");
    var drop = Find("drop");
    var feedback = Find("feedback");
    var pointer = Find("pointer");
    var stay = Find("stay");
    var leave = Find("leave");
    var status = Find("status");
    ulong pending = 0;

    Find("root").SetKeyHandler(EventPhase.Preview, (_, _, key) =>
    {
        if (!key.Is(FunctionKey.F8))
        {
            return false;
        }
        field.Focus();
        field.SelectAll();
        return true;
    });
    field.SetFocusHandler(FocusAction.Gained, EventPhase.Direct, (_, _, _) =>
    {
        Find("focus").Text = "Draft has focus";
        return false;
    });
    field.SetFocusHandler(FocusAction.Lost, EventPhase.Direct, (_, _, _) =>
    {
        Find("focus").Text = "Draft lost focus";
        return false;
    });
    pad.SetPointerHandler(PointerAction.Down, EventPhase.Direct, (sender, _, _, _) =>
    {
        sender.CapturePointer();
        pointer.Text = "Pointer captured";
        return true;
    });
    pad.SetPointerHandler(PointerAction.Move, EventPhase.Direct, (sender, _, x, y) =>
    {
        if (sender.HasPointerCapture)
        {
            pointer.Text = $"Dragging at {x}, {y}";
        }
        return false;
    });
    pad.SetPointerHandler(PointerAction.CaptureLost, EventPhase.Direct, (_, _, _, _) =>
    {
        pointer.Text = "Capture released";
        return false;
    });
    drop.SetDragFeedbackHandler(DropKind.Text | DropKind.Files, (_, drag) =>
    {
        bool copy = drag.AllowedEffects.HasFlag(DropEffect.Copy);
        feedback.Text = drag.Action switch
        {
            DragAction.Leave => "Drag cancelled",
            DragAction.Drop when copy => drag.Data!.Kind == DropKind.Text ? drag.Data.Text! : drag.Data.Files!.First(),
            _ => copy ? "Release to copy" : "Copy unavailable"
        };
        return copy ? DropEffect.Copy : DropEffect.None;
    });
    window.SetClosingHandler((_, request) =>
    {
        pending = request;
        stay.IsEnabled = leave.IsEnabled = true;
        status.Text = "Discard the draft and close?";
        return WindowCloseDecision.Defer;
    });
    void Complete(WindowCloseDecision decision)
    {
        ulong request = pending;
        pending = 0;
        stay.IsEnabled = leave.IsEnabled = false;
        status.Text = "Close cancelled. Draft retained.";
        window.CompleteClose(request, decision);
    }
    stay.SetAction(_ => Complete(WindowCloseDecision.Cancel));
    leave.SetAction(_ => Complete(WindowCloseDecision.Allow));
    if (!test && OperatingSystem.IsWindows())
    {
        var metrics = Find("window");
        window.SetStateHandler((_, state) =>
        {
            metrics.Text = $"{state.ClientWidth} x {state.ClientHeight} px  /  {state.Dpi} DPI  /  {state.Display}";
        });
    }
    app.OpenWindow();
    if (!test)
    {
        app.Run();
    }
    else
    {
        var host = new HostedSurface(app);
        host.Resize(660, 600);
        host.Focus(true);
        app.Poll();
        if (!host.KeyDown(FunctionKey.F8) || !field.HasFocus)
        {
            throw new InvalidOperationException("F8 did not focus the draft.");
        }
        var p = pad.ToWindow(new Point(18, 18));
        host.Pointer(PointerAction.Down, (int)p.X, (int)p.Y);
        host.Pointer(PointerAction.Move, -8, 100);
        if (!pad.HasPointerCapture || pointer.Text != "Dragging at -8, 100")
        {
            throw new InvalidOperationException("Pointer left the capture target.");
        }
        host.Pointer(PointerAction.Up, -8, 100);
        app.Poll();
        var d = drop.ToWindow(new Point(18, 18));
        host.Drag(DragAction.Enter, (int)d.X, (int)d.Y, DropKind.Text);
        host.Drag(DragAction.Drop, (int)d.X, (int)d.Y, data: new DropData(DropKind.Text, "Sample"));
        window.RequestClose();
        if (pad.HasPointerCapture || feedback.Text != "Sample" || pending == 0)
        {
            throw new InvalidOperationException($"Capture={pad.HasPointerCapture}, drop at {d}={feedback.Text}, close={pending}");
        }
        app.Poll();
        var button = stay.ToWindow(new Point(18, 18));
        host.Pointer(PointerAction.Down, (int)button.X, (int)button.Y);
        host.Pointer(PointerAction.Up, (int)button.X, (int)button.Y);
        if (pending != 0 || field.Text != "Replace this draft")
        {
            throw new InvalidOperationException("Cancelled close cleared the draft.");
        }
    }
}
