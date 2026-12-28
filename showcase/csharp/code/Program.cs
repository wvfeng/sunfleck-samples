using Sunfleck;

return ShowcaseController.Run(args, app =>
{
    var nodes = new ShowcaseLayout(app).Build();
    return id => nodes[id];
}, (app, model) => model.Connect());

internal sealed partial class ShowcaseController
{
    internal PropertyModel Connect()
    {
        var page = app.CreatePropertyModel(this);
        page.Bind(find("count"), PropertyTarget.Text, nameof(Count), stringFormat: "Count: {0}");
        page.Bind(find("bound_editor"), PropertyTarget.Text, nameof(SharedText), PropertyBindingMode.TwoWay);
        page.Bind(find("bound_peer"), PropertyTarget.Text, nameof(SharedText), PropertyBindingMode.TwoWay);
        page.Bind(find("snapshot"), PropertyTarget.Text, nameof(SharedText), PropertyBindingMode.OneTime);

        page.Bind(find("slider"), PropertyTarget.Value, nameof(Progress), PropertyBindingMode.TwoWay);
        page.Bind(find("progress"), PropertyTarget.Value, nameof(Progress));

        void Bind(string id, string command) => page.Bind(find(id), PropertyTarget.Command, command);
        Bind("increment", nameof(IncrementCommand));
        Bind("reset", nameof(ResetCommand));
        Bind("theme", nameof(ApplyThemeCommand));
        Bind("dark", nameof(ApplyThemeCommand));
        Bind("compact", nameof(ApplyThemeCommand));
        Bind("icon_button", nameof(ShowNoticeCommand));
        Bind("link", nameof(ShowNoticeCommand));
        Bind("search", nameof(SubmitSearchCommand));
        Bind("pages", nameof(CloseOverlaysCommand));
        Bind("menu", nameof(SelectMenuCommand));
        foreach (var action in new[] { "reset", "float", "hide", "show", "save", "restore" })
        {
            find("dock_" + action).BindCommand(app.CreateCommand(_ => DockAction(action)));
        }
        foreach (var (id, target) in new[] { ("show_popup", "popup"), ("show_dialog", "dialog"),
                                           ("close_dialog", "dialog"), ("close_context", "context") })
        {
            find(id).BindCommand(app.CreateCommand(_ => Toggle(target)));
        }
        return page;
    }
}
