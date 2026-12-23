using Sunfleck.Generated;

return ShowcaseController.Run(args, app => app.FindFleckNode, (app, model) =>
{
    app.RegisterFleckBindings();
    var page = Path.Combine(AppContext.BaseDirectory, "showcase.flkb");
    return app.LoadFleckResource(File.ReadAllBytes(page), model);
});
