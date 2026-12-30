using Sunfleck;

internal sealed class ShowcaseLayout(App app)
{
    private readonly Dictionary<string, Node> nodes = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, Node> Build()
    {
        app.SetWindowOptions("Sunfleck Showcase", 1000, 760);
        var pages = Add(null, NodeKind.NavigationView, id: "pages");
        BuildTheme(pages);
        BuildLayout(pages);
        BuildInputs(pages);
        BuildData(pages);
        BuildOverlays(pages);
        BuildDock(pages);
        app.SetRoot(pages);
        return nodes;
    }

    private Node Add(Node? parent, NodeKind kind, string? text = null, string? id = null)
    {
        var node = app.CreateNode(kind);
        if (text is not null)
        {
            node.Text = text;
        }
        if (id is not null)
        {
            nodes.Add(id, node);
        }
        parent?.Append(node);
        return node;
    }

    private Node AddMultilineEditor(Node? parent, string text)
    {
        var editor = Add(parent, NodeKind.TextBox);
        editor.SetProperty(PropertyTarget.AcceptsReturn, true);
        editor.Text = text;
        return editor;
    }

    private void BuildDock(Node pages)
    {
        var page = Add(pages, NodeKind.TabItem, "Dock");
        var toolbar = Add(page, NodeKind.ToolBar);
        string[] ids = ["dock_reset", "dock_float", "dock_hide", "dock_show", "dock_save", "dock_restore"];
        string[] labels = ["Reset layout", "Float editor", "Auto hide", "Show tools", "Save layout", "Restore layout"];
        for (int index = 0; index < ids.Length; ++index)
        {
            Add(toolbar, NodeKind.Button, labels[index], ids[index]);
        }
        var host = Add(page, NodeKind.DockHost, id: "dock");
        var dock = app.CreateDock(host);
        var a = dock.Register("dock_editor_a", "Editor A", AddMultilineEditor(null, "Edit this document, then float or move its tab."));
        dock.Register("dock_editor_b", "Editor B", AddMultilineEditor(null, "A second document with independent content."));
        var explorer = dock.Register("dock_explorer", "Explorer", AddMultilineEditor(null, "Project files and folders"), DockKind.Tool);
        var output = dock.Register("dock_output", "Output", AddMultilineEditor(null, "Build completed successfully."), DockKind.Tool);
        output.Move(explorer, DockPosition.Bottom);
        a.Activate();
        dock.CaptureDefault();
    }

    private Node TintedBorder(Node parent, double padding, uint color)
    {
        var border = Add(parent, NodeKind.Border);
        border.SetLayout(-1, padding);
        border.SetBrush(BrushTarget.Background, new Brush(BrushKind.Solid) { Color = new Color(color) });
        return border;
    }

    private Node Section(Node parent) => Add(TintedBorder(parent, 8, 0x14788898), NodeKind.StackPanel);

    private Node Tag(Node parent, string text)
    {
        var border = TintedBorder(parent, 4, 0x332688B0);
        Add(border, NodeKind.TextBlock, text);
        return border;
    }

    private void BuildTheme(Node pages)
    {
        var tabItem = Add(pages, NodeKind.TabItem, "Theme");
        var scrollView = Add(tabItem, NodeKind.ScrollView);
        Add(scrollView, NodeKind.TextBlock, "Sunfleck 组件展厅 · 主题和命令");
        var appearance = Section(scrollView);
        Add(appearance, NodeKind.Label, "ComboBox / Switch - Appearance");
        var theme = Add(appearance, NodeKind.ComboBox, id: "theme");
        Add(theme, NodeKind.ListItem, "Fluent 2");
        Add(theme, NodeKind.ListItem, "Material 3");
        Add(theme, NodeKind.ListItem, "Radix Themes");
        Add(theme, NodeKind.ListItem, "Apple Liquid Glass");
        Add(theme, NodeKind.ListItem, "Sunfleck Lite");
        Add(appearance, NodeKind.Switch, "Dark appearance", id: "dark");
        Add(appearance, NodeKind.Switch, "Compact density", id: "compact");
        var card = Section(scrollView);
        Add(card, NodeKind.Label, "Border / Button - Counter commands");
        Add(card, NodeKind.TextBlock, "Count: 0", id: "count");
        Add(card, NodeKind.Button, "Increment via Command", id: "increment");
        Add(card, NodeKind.Button, "Reset counter", id: "reset");
    }

    private void BuildLayout(Node pages)
    {
        var tabItem = Add(pages, NodeKind.TabItem, "Layout");
        var scrollView = Add(tabItem, NodeKind.ScrollView);
        var stackPanel = Add(scrollView, NodeKind.StackPanel);
        stackPanel.SetLayout(10, 6);
        var panel = Add(stackPanel, NodeKind.Panel);
        Add(panel, NodeKind.TextBlock, "StackPanel → Panel → TextBlock");
        var expanderExample = Section(stackPanel);
        Add(expanderExample, NodeKind.Label, "Expander");
        var options = Add(expanderExample, NodeKind.Expander);
        options.SetProperty(PropertyTarget.Header, "Advanced options (Down)");
        var settings = Add(options, NodeKind.StackPanel);
        settings.SetLayout(4, 0);
        Add(settings, NodeKind.CheckBox, "Show detailed results");
        Add(settings, NodeKind.CheckBox, "Enable notifications");
        var details = Add(expanderExample, NodeKind.Expander, "This content opens above the header.");
        details.SetProperty(PropertyTarget.Header, "Details (Up)");
        details.SetProperty(PropertyTarget.ExpandDirection, ExpandDirection.Up);
        details.SetProperty(PropertyTarget.IsExpanded, true);

        var flexExample = Section(stackPanel);
        Add(flexExample, NodeKind.Label, "Flex / Border / Button");
        var flex = Add(flexExample, NodeKind.Flex);
        var badge = Tag(flex, "Fixed");
        badge.Width = 100;
        Add(flex, NodeKind.Button, "Growing Flex item");
        var gridExample = Section(stackPanel);
        Add(gridExample, NodeKind.Label, "Grid / Border");
        var grid = Add(gridExample, NodeKind.Grid);
        grid.SetGridTracks([], [new(GridUnit.Pixels, 130), new(GridUnit.Star)]);
        var card = TintedBorder(grid, 8, 0x14788898);
        card.Width = 130;
        Add(card, NodeKind.TextBlock, "Fixed track");
        Add(grid, NodeKind.TextBlock, "Star track").SetGridCell(0, 1);
        var wrapExample = Section(stackPanel);
        Add(wrapExample, NodeKind.Label, "WrapPanel");
        var wrapPanel = Add(wrapExample, NodeKind.WrapPanel);
        var button = Add(wrapPanel, NodeKind.Button, "Wrap A");
        button.Width = 300;
        var button2 = Add(wrapPanel, NodeKind.Button, "Wrap B");
        button2.Width = 300;
        var button3 = Add(wrapPanel, NodeKind.Button, "Wrap C");
        button3.Width = 300;
        var dockExample = Section(stackPanel);
        Add(dockExample, NodeKind.Label, "DockPanel");
        var dockPanel = Add(dockExample, NodeKind.DockPanel);
        var badge2 = Tag(dockPanel, "Dock Bottom");
        badge2.SetDock(DockEdge.Bottom);
        Add(dockPanel, NodeKind.TextBlock, "Remaining area");
        var splitExample = Section(stackPanel);
        Add(splitExample, NodeKind.Label, "SplitView");
        var splitView = Add(splitExample, NodeKind.SplitView);
        splitView.Value = 40;
        Add(splitView, NodeKind.TextBlock, "Drag the divider");
        Add(splitView, NodeKind.TextBlock, "Right pane");
        var overlayExample = Section(stackPanel);
        Add(overlayExample, NodeKind.Label, "Grid / ProgressBar");
        var overlay = Add(overlayExample, NodeKind.Grid);
        overlay.SetGridTracks([], [new(GridUnit.Star), new(GridUnit.Pixels, 52)]);
        var progressBar = Add(overlay, NodeKind.ProgressBar);
        progressBar.Value = 65;
        Add(overlay, NodeKind.Label, "65%").SetGridCell(0, 1);
    }

    private void BuildInputs(Node pages)
    {
        var tabItem = Add(pages, NodeKind.TabItem, "Inputs");
        var scrollView = Add(tabItem, NodeKind.ScrollView);
        var toolbarExample = Section(scrollView);
        Add(toolbarExample, NodeKind.Label, "ToolBar / InfoBar - Click an action");
        var toolBar = Add(toolbarExample, NodeKind.ToolBar);
        new Sunfleck.Elements.Button(Add(toolBar, NodeKind.Button, "Button", id: "icon_button")).Icon = "Info";
        new Sunfleck.Elements.ToggleButton(Add(toolBar, NodeKind.ToggleButton, "ToggleButton")).IsChecked = null;
        Add(toolBar, NodeKind.Hyperlink, "Hyperlink: show message", id: "link");
        var search = new Sunfleck.Elements.TextBox(Add(toolbarExample, NodeKind.TextBox, id: "search"));
        search.PlaceholderText = "Search - press Enter to update the InfoBar";
        search.IsClearButtonEnabled = true;
        Add(toolbarExample, NodeKind.InfoBar, "Try the toolbar or submit a search.", id: "notice");
        var choiceExample = Section(scrollView);
        Add(choiceExample, NodeKind.Label, "CheckBox / Switch / RadioButton");
        var defaults = Add(choiceExample, NodeKind.Flex);
        Add(defaults, NodeKind.CheckBox, "CheckBox");
        var custom = new Sunfleck.Elements.CheckBox(Add(defaults, NodeKind.CheckBox, "Custom icon"));
        custom.Icon = "Pin";
        custom.IsChecked = true;
        var disabledCheck = new Sunfleck.Elements.CheckBox(Add(defaults, NodeKind.CheckBox, "Disabled"));
        disabledCheck.IsChecked = true;
        disabledCheck.IsEnabled = false;
        var states = Add(choiceExample, NodeKind.Flex);
        void AddCheckBox(string text, bool? isChecked)
        {
            var option = new Sunfleck.Elements.CheckBox(Add(states, NodeKind.CheckBox, text));
            option.Height = 72;
            option.IsThreeState = true;
            option.IsChecked = isChecked;
        }
        AddCheckBox("Unchecked", false);
        AddCheckBox("Checked", true);
        AddCheckBox("Indeterminate", null);
        var switches = Add(choiceExample, NodeKind.Flex);
        Add(switches, NodeKind.Switch, "Switch");
        var largeSwitch = new Sunfleck.Elements.Switch(Add(switches, NodeKind.Switch, "Large switch"));
        largeSwitch.Height = 54;
        largeSwitch.IsChecked = true;
        var disabledSwitch = new Sunfleck.Elements.Switch(Add(switches, NodeKind.Switch, "Disabled"));
        disabledSwitch.Height = 54;
        disabledSwitch.IsChecked = true;
        disabledSwitch.IsEnabled = false;
        var flex = Add(choiceExample, NodeKind.Flex);
        new Sunfleck.Elements.RadioButton(Add(flex, NodeKind.RadioButton, "First")).IsChecked = true;
        Add(flex, NodeKind.RadioButton, "Second").Height = 54;
        var disabledRadio = Add(flex, NodeKind.RadioButton, "Disabled");
        disabledRadio.Height = 54;
        disabledRadio.IsEnabled = false;
        var rangeExample = Section(scrollView);
        Add(rangeExample, NodeKind.Label, "SpinBox / Slider / ProgressBar");
        Add(rangeExample, NodeKind.Label, "SpinBox - 2 to 200 in steps of 2");
        var spinBox = new Sunfleck.Elements.SpinBox(Add(rangeExample, NodeKind.SpinBox));
        spinBox.Value = 12;
        spinBox.Minimum = 2;
        spinBox.Maximum = 200;
        spinBox.SmallChange = 2;
        Add(rangeExample, NodeKind.Label, "Slider - Drag to update the ProgressBar");
        Add(rangeExample, NodeKind.Slider, id: "slider").Height = 48;
        Add(rangeExample, NodeKind.Label, "ProgressBar - Follows the slider");
        Add(rangeExample, NodeKind.ProgressBar, id: "progress").Height = 48;
        Add(rangeExample, NodeKind.Label, "Fractional Slider - From -10 to 10 in steps of 0.125");
        var fine = new Sunfleck.Elements.Slider(Add(rangeExample, NodeKind.Slider));
        fine.Minimum = -10;
        fine.Maximum = 10;
        fine.SmallChange = 0.125;
        fine.Value = -1.25;
        Add(rangeExample, NodeKind.Label, "NumericBox - Edit precise values, display two places");
        var amount = new NumericBox(app, new NumericBoxOptions(Step: 0.125m, DisplayDigits: 2,
            Culture: System.Globalization.CultureInfo.InvariantCulture));
        rangeExample.Append(amount.Editor);
        amount.Edit("1.235");
        amount.TryCommit();
        Add(rangeExample, NodeKind.Label, "Separator");
        Add(rangeExample, NodeKind.Separator);
        var editorExample = Section(scrollView);
        Add(editorExample, NodeKind.Label, "Label / TextBox - Click the label to focus");
        var label = Add(editorExample, NodeKind.Label, "Click this label to focus the editor, then press F8 to select all");
        var editor = Add(editorExample, NodeKind.TextBox, "Edit this text / 编辑", id: "editor");
        new Sunfleck.Elements.TextBox(editor).IsClearButtonEnabled = true;
        var bindingExample = Section(scrollView);
        Add(bindingExample, NodeKind.Label, "TextBox - TwoWay and OneTime bindings");
        Add(bindingExample, NodeKind.TextBlock, "TwoWay: edit either field to update both");
        Add(bindingExample, NodeKind.TextBox, id: "bound_editor");
        Add(bindingExample, NodeKind.TextBox, id: "bound_peer");
        Add(bindingExample, NodeKind.TextBlock, "OneTime snapshot:");
        Add(bindingExample, NodeKind.TextBlock, id: "snapshot");
        var textInputs = Section(scrollView);
        Add(textInputs, NodeKind.Label, "PasswordBox / TextBox");
        Add(textInputs, NodeKind.Label, "PasswordBox");
        Add(textInputs, NodeKind.PasswordBox, "Secret");
        Add(textInputs, NodeKind.Label, "TextBox (multiline)");
        AddMultilineEditor(textInputs, "First line\n第二行");
        var imageExample = Section(scrollView);
        Add(imageExample, NodeKind.Label, "Image / Icon");
        var flex2 = Add(imageExample, NodeKind.Flex);
        var sampleImage = Add(flex2, NodeKind.Image, id: "sample_image");
        sampleImage.Width = 48;
        sampleImage.Height = 48;
        sampleImage.SetStretch(Stretch.Uniform);
        var icon = Add(flex2, NodeKind.Icon, id: "sample_icon");
        icon.Width = 48;
        icon.Height = 48;
        var settings = new Sunfleck.Elements.Icon(icon);
        settings.Source = "Settings";
        settings.AccessibleName = "Settings";
        label.SetAnchor(nodes["editor"]);
    }

    private void BuildData(Node pages)
    {
        var tabItem = Add(pages, NodeKind.TabItem, "Data");
        var scrollView = Add(tabItem, NodeKind.ScrollView);
        var comboExample = Section(scrollView);
        Add(comboExample, NodeKind.Label, "ComboBox / ListItem");
        var comboBox = Add(comboExample, NodeKind.ComboBox);
        Add(comboBox, NodeKind.ListItem, "Alpha");
        Add(comboBox, NodeKind.ListItem, "Beta");
        Add(comboBox, NodeKind.ListItem, "Gamma");
        new Sunfleck.Elements.ComboBox(comboBox).SelectedIndex = 1;
        var listExample = Section(scrollView);
        Add(listExample, NodeKind.Label, "ListView / ListItem");
        var listView = Add(listExample, NodeKind.ListView);
        Add(listView, NodeKind.ListItem, "List Alpha");
        Add(listView, NodeKind.ListItem, "List Beta");
        Add(listView, NodeKind.ListItem, "List Gamma");
        var itemsExample = Section(scrollView);
        Add(itemsExample, NodeKind.Label, "ItemsControl");
        Add(itemsExample, NodeKind.ItemsControl, id: "items");
        var treeExample = Section(scrollView);
        Add(treeExample, NodeKind.Label, "TreeView / TreeItem");
        var treeView = Add(treeExample, NodeKind.TreeView);
        var treeItem = Add(treeView, NodeKind.TreeItem, "level 1, item 1");
        Add(treeItem, NodeKind.TreeItem, "level 2, item 1");
        Add(treeItem, NodeKind.TreeItem, "level 2, item 2");
        Add(treeItem, NodeKind.TreeItem, "level 2, item 3");
        new Sunfleck.Elements.TreeItem(treeItem).IsExpanded = true;
        var collapsed = Add(treeView, NodeKind.TreeItem, "level 1, item 2");
        Add(collapsed, NodeKind.TreeItem, "level 2, item 1");
        Add(treeView, NodeKind.TreeItem, "level 1, item 3");
        var tableExample = Section(scrollView);
        Add(tableExample, NodeKind.Label, "DataGrid / Border / TextBox");
        Add(tableExample, NodeKind.TextBlock, "DataGrid: scroll and click a value to edit");
        var table = Add(tableExample, NodeKind.DataGrid, id: "table");
        table.Height = 260;
        for (int index = 1; index <= 12; index++)
        {
            var row = Add(table, NodeKind.Grid);
            row.SetGridTracks([], [new(GridUnit.Pixels,90), new(GridUnit.Star)]);
            Tag(row, $"Row {index:00}").Width = 90;
            Add(row, NodeKind.TextBox, $"Editable value {index}", index == 1 ? "cell" : null).SetGridCell(0,1);
        }
    }

    private void BuildOverlays(Node pages)
    {
        var tabItem = Add(pages, NodeKind.TabItem, "Overlays");
        var scrollView = Add(tabItem, NodeKind.ScrollView);
        var menuExample = Section(scrollView);
        Add(menuExample, NodeKind.Label, "MenuBar / ComboBox - Open Actions");
        var menuBar = Add(menuExample, NodeKind.MenuBar);
        var menu = Add(menuBar, NodeKind.ComboBox, "Actions", id: "menu");
        Add(menu, NodeKind.ListItem, "Show dialog");
        Add(menu, NodeKind.ListItem, "Show popup");
        var popupExample = Section(scrollView);
        Add(popupExample, NodeKind.Label, "Popup - Click the button to toggle");
        Add(popupExample, NodeKind.Button, "Toggle popup", id: "show_popup");
        var popup = Add(popupExample, NodeKind.Popup, id: "popup");
        Add(popup, NodeKind.InfoBar, "Popup content");
        var contextExample = Section(scrollView);
        Add(contextExample, NodeKind.Label, "Tooltip / ContextMenu - Hover or right-click");
        Add(contextExample, NodeKind.Button, "Hover or right-click", id: "target");
        var tooltip = Add(contextExample, NodeKind.Tooltip);
        Add(tooltip, NodeKind.TextBlock, "Tooltip from an anchor reference");
        var context = Add(contextExample, NodeKind.ContextMenu, id: "context");
        Add(context, NodeKind.Button, "Close context menu", id: "close_context");
        var dialogExample = Section(scrollView);
        Add(dialogExample, NodeKind.Label, "Dialog - Open and dismiss");
        Add(dialogExample, NodeKind.Button, "Open modal dialog", id: "show_dialog");
        var dialog = Add(dialogExample, NodeKind.Dialog, id: "dialog");
        Add(dialog, NodeKind.TextBlock, "Modal dialog");
        Add(dialog, NodeKind.Button, "Close", id: "close_dialog");
        var spinnerExample = Section(scrollView);
        Add(spinnerExample, NodeKind.Label, "Spinner");
        Add(spinnerExample, NodeKind.Spinner).Height = 54;
        var tabsExample = Section(scrollView);
        Add(tabsExample, NodeKind.Label, "TabView / TabItem");
        var tabs = Add(tabsExample, NodeKind.TabView, id: "tabs");
        var tabItem2 = Add(tabs, NodeKind.TabItem, "Overview");
        Add(tabItem2, NodeKind.TextBlock, "First tab page");
        var tabItem3 = Add(tabs, NodeKind.TabItem, "Details");
        Add(tabItem3, NodeKind.TextBlock, "Second tab page");
        popup.SetAnchor(nodes["show_popup"]);
        tooltip.SetAnchor(nodes["target"]);
        context.SetAnchor(nodes["target"]);
    }
}
