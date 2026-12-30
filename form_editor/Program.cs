using Sunfleck;
using System.Globalization;

bool test = args.Contains("--test");
using (var app = new App(Renderer.Software, test))
{
    using (var services = app.CreatePropertyModel())
    {
        app.LoadFleck(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "MainWindow.fleck")));
        services.EnableTextCollection();
        services.SpliceModels(0, 0, ("Storage", null), ("Compute", null), ("Backup", null));
        var choice = new EditableChoice(app, services);
        var dates = new DatePickerOptions(Nullable: false);
        var start = new DatePicker(app, dates);
        var end = new Sunfleck.Calendar(app, dates);
        app.FindFleckNode("service").Append(choice.Root);
        app.FindFleckNode("start").Append(start.Root);
        app.FindFleckNode("end").Append(end.Root);
        var rate = new NumericBox(app.FindFleckNode("rate"));
        var units = app.FindFleckNode("units");
        var status = app.FindFleckNode("status");
        var summary = app.FindFleckNode("summary");
        var today = DateOnly.FromDateTime(DateTime.Today);
        var saved = new Quote(services.GetItem(0).Identity, today, today.AddDays(6), 12.50m, 2);

        void Revert()
        {
            choice.Select(saved.Service);
            start.Value = saved.Start;
            end.Value = saved.End;
            rate.Edit(saved.Rate.ToString(CultureInfo.InvariantCulture));
            rate.TryCommit();
            units.Value = saved.Units;
            status.Text = "Editing last saved values.";
        }

        void Save()
        {
            if (!choice.TryCommit() || !start.TryCommit() || !end.TryCommit() || !rate.TryCommit() ||
                rate.ExactValue is not { } amount || !amount.TryToDecimal(out var price) || decimal.Round(price, 2) != price)
            {
                status.Text = "Confirm the service and dates. Use a rate with at most two decimal places.";
                return;
            }
            int days = end.Value!.Value.DayNumber - start.Value!.Value.DayNumber + 1;
            if (days <= 0)
            {
                status.Text = "End date must be on or after the start date.";
                return;
            }
            saved = new Quote(choice.SelectedIdentity, start.Value.Value, end.Value.Value, price, units.Value);
            summary.Text = FormattableString.Invariant($"{choice.Text}  /  {days} days x {saved.Units} units  /  USD {price * days * saved.Units:F2}");
            status.Text = "Quote saved for this session.";
        }

        app.FindFleckNode("save").SetAction(_ => Save());
        app.FindFleckNode("cancel").SetAction(_ => Revert());
        Revert();
        app.OpenWindow();
        if (test)
        {
            app.Poll();
            choice.Query("Compute");
            start.Edit("2024-02-28");
            end.Edit("2024-02-29");
            rate.Edit("0.10");
            if (!choice.TryCommit() || !start.TryCommit() || !end.TryCommit() || !rate.TryCommit())
            {
                throw new InvalidOperationException("Failed to confirm quote fields.");
            }
            var host = new HostedSurface(app);
            host.Focus(true);
            app.Poll();
            var button = app.FindFleckNode("save").ToWindow(new Point(18, 18));
            host.Pointer(PointerAction.Down, (int)button.X, (int)button.Y);
            host.Pointer(PointerAction.Up, (int)button.X, (int)button.Y);
            if (!summary.Text.Contains("Compute") || !summary.Text.EndsWith("0.40"))
            {
                throw new InvalidOperationException(summary.Text + status.Text);
            }
            rate.Edit("0.125");
            Save();
            Revert();
            if (rate.Value != 0.10m)
            {
                throw new InvalidOperationException("Fractional cents replaced the saved rate.");
            }
            end.Edit("2024-02-27");
            Save();
            Revert();
            if (end.Value != new DateOnly(2024, 2, 29) || rate.Value != 0.10m)
            {
                throw new InvalidOperationException("Invalid quote replaced saved values.");
            }
        }
        else
        {
            app.Run();
        }
    }
}

internal record Quote(ulong Service, DateOnly Start, DateOnly End, decimal Rate, uint Units);
