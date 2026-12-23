using Sunfleck;

internal sealed partial class ShowcaseController
{
    public void Snapshot(string path)
    {
        using (var stream = File.Create(path))
        {
            for (uint page = 0; page < 6; page++)
            {
                find("pages").Value = page;
                app.Poll();
                stream.Write(app.ReadPixels().Rgba);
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

        for (uint page = 0; page < 5; page++)
        {
            find("pages").Value = page;
            app.Poll();
        }
        app.ActivateButton();
        return find("popup").Value == 1;
    }
}
