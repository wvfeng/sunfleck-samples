using Sunfleck;

internal sealed partial class ShowcaseController
{
    public void Snapshot(string path, bool includeScroll)
    {
        // Render the Spinner at the same phase in both processes.
        app.SetReducedMotion(true);
        using (var stream = File.Create(path))
        {
            for (uint page = 0; page < 6; page++)
            {
                find("pages").Value = page;
                app.Poll();
                stream.Write(app.ReadPixels().Rgba);
            }
            if (includeScroll)
            {
                // The progress label, icon and editable grid are below the initial viewport.
                var surface = new HostedSurface(app);
                for (uint page = 1; page <= 3; page++)
                {
                    find("pages").Value = page;
                    app.Poll();
                    surface.Scroll(200, 80, 4096);
                    app.Poll();
                    stream.Write(app.ReadPixels().Rgba);
                }
            }
        }
    }

    private void VerifyDock()
    {
        var restore = find("dock_restore");
        if (restore.IsEnabled)
        {
            throw new InvalidOperationException("Restore must be disabled before saving a layout.");
        }
        var dock = app.CreateDock(find("dock"));
        var explorer = dock.Find("dock_explorer");
        var output = dock.Find("dock_output");
        DockAction("hide");
        output.AutoHide(DockEdge.Bottom);
        DockAction("save");
        if (!restore.IsEnabled)
        {
            throw new InvalidOperationException("Saving a layout must enable Restore.");
        }
        output.Hide();
        DockAction("show");
        if (explorer.State != DockState.Docked || output.State != DockState.Docked)
        {
            throw new InvalidOperationException("Show tools must pin both Explorer and Output.");
        }
        DockAction("restore");
        if (explorer.State != DockState.AutoHidden || output.State != DockState.AutoHidden)
        {
            throw new InvalidOperationException("Restore must recover both auto-hidden tools.");
        }
        DockAction("reset");
    }

    private void VerifyInputs(HostedSurface surface)
    {
        if (new Sunfleck.Elements.Icon(find("sample_icon")).Source != "Settings")
        {
            throw new InvalidOperationException("Expected a built-in Settings icon.");
        }
        var editor = find("search");
        surface.Focus(true);
        // The editor is below the first viewport of the Inputs page.
        surface.Scroll(200, 80, 900);
        app.Poll();
        var selection = find("editor");
        selection.Focus();
        if (!surface.KeyDown(FunctionKey.F8) || selection.TextSelection.End != selection.Text.Length)
        {
            throw new InvalidOperationException("F8 must select the complete editor text.");
        }
        surface.Scroll(200, 80, -900);
        app.Poll();
        editor.Focus();
        foreach (var query in new[] { "Sunfleck", "" })
        {
            editor.Text = query;
            surface.Key(HostedKey.Activate);
            string expected = query.Length == 0 ? "Type a search term and press Enter." : query;
            if (find("notice").Text != expected)
            {
                throw new InvalidOperationException("Submitting a search must update the InfoBar.");
            }
        }
    }

    public bool Verify()
    {
        app.Poll();
        app.ActivateButton();
        if (find("count").Text != "Count: 1")
        {
            return false;
        }

        Progress = 72;
        if (find("slider").Value != 72 || find("progress").Value != 72)
        {
            return false;
        }
        SharedText = "Updated by C#";
        if (find("bound_editor").Text != "Updated by C#" ||
            find("bound_peer").Text != "Updated by C#" || find("snapshot").Text != "Shared text")
        {
            return false;
        }

        find("theme").Value = (uint)BuiltinTheme.Material3;
        find("dark").Value = 1;
        ApplyTheme();
        app.Poll();
        var frame = app.ReadPixels();
        // Sample the padding, away from the antialiased corner rim.
        int background = frame.Width >= 16 && frame.Height >= 8
            ? checked((int)(((frame.Height - 8) * frame.Width + frame.Width - 16) * 4)) : 0;
        if (frame.Width != 1000 || frame.Height != 760 ||
            frame.Rgba[background] != 0x17 || frame.Rgba[background + 1] != 0x12 || frame.Rgba[background + 2] != 0x1b)
        {
            return false;
        }

        var surface = new HostedSurface(app);
        var pages = find("pages");
        for (uint page = 1; page < 5; page++)
        {
            pages.Value = page;
            app.Poll();
            if (page == 2)
            {
                VerifyInputs(surface);
            }
        }
        app.ActivateButton();
        app.Poll();
        if (find("popup").Value != 1)
        {
            return false;
        }
        pages.GetChild(TreeKind.Logical, 5).Focus();
        surface.Key(HostedKey.Activate);
        app.Poll();
        if (pages.Value != 5 || find("popup").Value != 0)
        {
            return false;
        }
        VerifyDock();
        return true;
    }
}
