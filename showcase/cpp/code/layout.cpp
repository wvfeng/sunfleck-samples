#include "showcase.h"

#include <cstdio>

static ui_result set_string(ui_node* node, ui_property property, const char* text)
{
    ui_binding_value value = {UI_VALUE_STRING};
    value.string = text;
    return ui_node_set_property(node, property, &value);
}

static ui_result set_fixed_width(ui_node* node, double pixels) {
    ui_binding_value value = {UI_VALUE_LENGTH};
    value.integer = UI_LENGTH_PIXELS; value.number = pixels;
    return ui_node_set_property(node, UI_PROPERTY_WIDTH, &value);
}


namespace {
struct layout_builder {
    ui_app* app;
    showcase_nodes* nodes;
    ui_result status;
};

static void check_result(layout_builder* layout, ui_result status)
{
    if (layout->status == UI_OK) {
        layout->status = status;
    }
}

static ui_node* add(layout_builder* layout, ui_node* parent, ui_node_kind kind, const char* text)
{
    if (layout->status != UI_OK) {
        return nullptr;
    }
    ui_node* node = nullptr;
    check_result(layout, ui_node_create(layout->app, kind, &node));
    if (layout->status == UI_OK && text) {
        check_result(layout, ui_node_set_text(node, text));
    }
    if (layout->status == UI_OK && parent) {
        check_result(layout, ui_node_append(parent, node));
    }
    return node;
}

static ui_node* tinted_border(layout_builder* layout, ui_node* parent, double padding, uint32_t color)
{
    ui_node* border = add(layout, parent, UI_BORDER, nullptr);
    if (border) {
        ui_brush_desc brush = {UI_BRUSH_SOLID};
        brush.color.argb = color;
        check_result(layout, ui_node_set_layout(border, -1, padding));
        check_result(layout, ui_node_set_brush(border, UI_BRUSH_BACKGROUND, &brush));
    }
    return border;
}

static ui_node* section(layout_builder* layout, ui_node* parent)
{
    ui_node* border = tinted_border(layout, parent, 8, 0x14788898);
    return add(layout, border, UI_STACK_PANEL, nullptr);
}

static ui_node* tag(layout_builder* layout, ui_node* parent, const char* text)
{
    ui_node* border = tinted_border(layout, parent, 4, 0x332688B0);
    add(layout, border, UI_TEXT_BLOCK, text);
    return border;
}

static ui_node* page(layout_builder* layout, const char* title)
{
    ui_node* tab = add(layout, layout->nodes->handles[SHOWCASE_PAGES], UI_TAB_ITEM, title);
    return add(layout, tab, UI_SCROLL_VIEW, nullptr);
}

static void build_theme(layout_builder* layout)
{
    ui_node** handles = layout->nodes->handles;
    ui_node* content = page(layout, "Theme");
    add(layout, content, UI_TEXT_BLOCK,
        "Sunfleck 组件展厅 · 主题和命令");
    ui_node* appearance = section(layout, content);
    add(layout, appearance, UI_LABEL, "ComboBox / Switch - Appearance");
    ui_node* theme = add(layout, appearance, UI_COMBO_BOX, nullptr);
    handles[SHOWCASE_THEME] = theme;
    for (int i = 0; i < UI_BUILTIN_THEME_COUNT; ++i) {
        add(layout, theme, UI_LIST_ITEM, ui_builtin_theme_name((ui_builtin_theme)i));
    }
    handles[SHOWCASE_DARK] = add(layout, appearance, UI_SWITCH, "Dark appearance");
    handles[SHOWCASE_COMPACT] = add(layout, appearance, UI_SWITCH, "Compact density");

    ui_node* card = section(layout, content);
    add(layout, card, UI_LABEL, "Border / Button - Counter commands");
    handles[SHOWCASE_COUNT] = add(layout, card, UI_TEXT_BLOCK, "Count: 0");
    handles[SHOWCASE_INCREMENT] = add(layout, card, UI_BUTTON, "Increment via Command");
    handles[SHOWCASE_RESET] = add(layout, card, UI_BUTTON, "Reset counter");
}

static void build_layout(layout_builder* layout)
{
    ui_node* content = page(layout, "Layout");
    ui_node* stack = add(layout, content, UI_STACK_PANEL, nullptr);
    check_result(layout, ui_node_set_layout(stack, 10, 6));

    ui_node* panel = add(layout, stack, UI_PANEL, nullptr);
    add(layout, panel, UI_TEXT_BLOCK, "StackPanel → Panel → TextBlock");

    ui_node* expander_example = section(layout, stack);
    add(layout, expander_example, UI_LABEL, "Expander");
    ui_node* options = add(layout, expander_example, UI_EXPANDER, nullptr);
    const ui_binding_value options_header = {.kind = UI_VALUE_STRING, .string = "Advanced options (Down)"};
    check_result(layout, ui_node_set_property(options, UI_PROPERTY_HEADER, &options_header));
    ui_node* settings = add(layout, options, UI_STACK_PANEL, nullptr);
    check_result(layout, ui_node_set_layout(settings, 4, 0));
    add(layout, settings, UI_CHECK_BOX, "Show detailed results");
    add(layout, settings, UI_CHECK_BOX, "Enable notifications");
    ui_node* details = add(layout, expander_example, UI_EXPANDER, "This content opens above the header.");
    const ui_binding_value details_header = {.kind = UI_VALUE_STRING, .string = "Details (Up)"};
    const ui_binding_value up = {.kind = UI_VALUE_ENUM, .integer = UI_EXPAND_UP};
    const ui_binding_value expanded = {.kind = UI_VALUE_BOOL, .integer = 1};
    check_result(layout, ui_node_set_property(details, UI_PROPERTY_HEADER, &details_header));
    check_result(layout, ui_node_set_property(details, UI_PROPERTY_EXPAND_DIRECTION, &up));
    check_result(layout, ui_node_set_property(details, UI_PROPERTY_IS_EXPANDED, &expanded));

    ui_node* flex_example = section(layout, stack);
    add(layout, flex_example, UI_LABEL, "Flex / Border / Button");
    ui_node* flex = add(layout, flex_example, UI_FLEX, nullptr);
    ui_node* fixed = tag(layout, flex, "Fixed");
    check_result(layout, set_fixed_width(fixed, 100));
    add(layout, flex, UI_BUTTON, "Growing Flex item");

    ui_node* grid_example = section(layout, stack);
    add(layout, grid_example, UI_LABEL, "Grid / Border");
    ui_node* grid = add(layout, grid_example, UI_GRID, nullptr);
    const ui_grid_track columns[] = {{UI_GRID_PIXELS, 130}, {UI_GRID_STAR, 1}};
    check_result(layout, ui_grid_set_tracks(grid, nullptr, 0, columns, 2));
    ui_node* card = tinted_border(layout, grid, 8, 0x14788898);
    check_result(layout, set_fixed_width(card, 130));
    add(layout, card, UI_TEXT_BLOCK, "Fixed track");
    ui_node* star = add(layout, grid, UI_TEXT_BLOCK, "Star track");
    check_result(layout, ui_node_set_grid_cell(star, 0, 1, 1, 1));

    ui_node* wrap_example = section(layout, stack);
    add(layout, wrap_example, UI_LABEL, "WrapPanel");
    ui_node* wrap = add(layout, wrap_example, UI_WRAP_PANEL, nullptr);
    const char* const labels[] = {"Wrap A", "Wrap B", "Wrap C"};
    for (unsigned i = 0; i < 3; ++i) {
        ui_node* button = add(layout, wrap, UI_BUTTON, labels[i]);
        check_result(layout, set_fixed_width(button, 300));
    }

    ui_node* dock_example = section(layout, stack);
    add(layout, dock_example, UI_LABEL, "DockPanel");
    ui_node* dock = add(layout, dock_example, UI_DOCK_PANEL, nullptr);
    ui_node* bottom = tag(layout, dock, "Dock Bottom");
    check_result(layout, ui_node_set_dock(bottom, UI_DOCK_BOTTOM));
    add(layout, dock, UI_TEXT_BLOCK, "Remaining area");

    ui_node* split_example = section(layout, stack);
    add(layout, split_example, UI_LABEL, "SplitView");
    ui_node* split = add(layout, split_example, UI_SPLIT_VIEW, nullptr);
    add(layout, split, UI_TEXT_BLOCK, "Drag the divider");
    add(layout, split, UI_TEXT_BLOCK, "Right pane");
    check_result(layout, ui_node_set_value(split, 40));

    ui_node* overlay_example = section(layout, stack);
    add(layout, overlay_example, UI_LABEL, "Grid / ProgressBar");
    ui_node* overlay = add(layout, overlay_example, UI_GRID, nullptr);
    const ui_grid_track progress_columns[] = {{UI_GRID_STAR, 1}, {UI_GRID_PIXELS, 52}};
    check_result(layout, ui_grid_set_tracks(overlay, nullptr, 0, progress_columns, 2));
    ui_node* progress = add(layout, overlay, UI_PROGRESS_BAR, nullptr);
    check_result(layout, ui_node_set_value(progress, 65));
    ui_node* percent = add(layout, overlay, UI_LABEL, "65%");
    check_result(layout, ui_node_set_grid_cell(percent, 0, 1, 1, 1));
}

static void build_inputs(layout_builder* layout)
{
    ui_node** handles = layout->nodes->handles;
    ui_node* content = page(layout, "Inputs");
    ui_node* toolbar_example = section(layout, content);
    add(layout, toolbar_example, UI_LABEL, "ToolBar / InfoBar - Click an action");
    ui_node* toolbar = add(layout, toolbar_example, UI_TOOL_BAR, nullptr);
    handles[SHOWCASE_ICON_BUTTON] = add(layout, toolbar, UI_BUTTON, "Button");
    check_result(layout, set_string(handles[SHOWCASE_ICON_BUTTON], UI_PROPERTY_ICON, "Info"));
    ui_node* toggle = add(layout, toolbar, UI_TOGGLE_BUTTON, "ToggleButton");
    check_result(layout, ui_node_set_value(toggle, 2));
    handles[SHOWCASE_LINK] = add(layout, toolbar, UI_HYPERLINK, "Hyperlink: show message");
    handles[SHOWCASE_SEARCH] = add(layout, toolbar_example, UI_TEXT_BOX, nullptr);
    if (handles[SHOWCASE_SEARCH]) {
        check_result(layout, ui_node_set_placeholder_text(handles[SHOWCASE_SEARCH], "Search - press Enter to update the InfoBar"));
        check_result(layout, ui_node_set_is_clear_button_enabled(handles[SHOWCASE_SEARCH], 1));
    }
    handles[SHOWCASE_NOTICE] = add(layout, toolbar_example, UI_INFO_BAR, "Try the toolbar or submit a search.");
    ui_node* choice_example = section(layout, content);
    add(layout, choice_example, UI_LABEL, "CheckBox / Switch / RadioButton");
    ui_node* defaults = add(layout, choice_example, UI_FLEX, nullptr);
    add(layout, defaults, UI_CHECK_BOX, "CheckBox");
    ui_node* custom = add(layout, defaults, UI_CHECK_BOX, "Custom icon");
    check_result(layout, set_string(custom, UI_PROPERTY_ICON, "Pin"));
    check_result(layout, ui_node_set_value(custom, 1));
    ui_node* locked = add(layout, defaults, UI_CHECK_BOX, "Disabled");
    check_result(layout, ui_node_set_value(locked, 1));
    check_result(layout, ui_node_set_enabled(locked, 0));
    ui_node* states = add(layout, choice_example, UI_FLEX, nullptr);
    const char* const check_labels[] = {"Unchecked", "Checked", "Indeterminate"};
    ui_binding_value three_state = {UI_VALUE_BOOL};
    three_state.integer = 1;
    for (unsigned i = 0; i < 3; ++i) {
        ui_node* option = add(layout, states, UI_CHECK_BOX, check_labels[i]);
        check_result(layout, ui_node_set_height(option, 72));
        check_result(layout, ui_node_set_property(option, UI_PROPERTY_IS_THREE_STATE, &three_state));
        check_result(layout, ui_node_set_value(option, i));
    }
    ui_node* switches = add(layout, choice_example, UI_FLEX, nullptr);
    add(layout, switches, UI_SWITCH, "Switch");
    ui_node* enlarged = add(layout, switches, UI_SWITCH, "Large switch");
    check_result(layout, ui_node_set_height(enlarged, 54));
    check_result(layout, ui_node_set_value(enlarged, 1));
    ui_node* disabled_switch = add(layout, switches, UI_SWITCH, "Disabled");
    check_result(layout, ui_node_set_height(disabled_switch, 54));
    check_result(layout, ui_node_set_value(disabled_switch, 1));
    check_result(layout, ui_node_set_enabled(disabled_switch, 0));

    ui_node* radio_group = add(layout, choice_example, UI_FLEX, nullptr);
    ui_node* first = add(layout, radio_group, UI_RADIO_BUTTON, "First");
    ui_node* second = add(layout, radio_group, UI_RADIO_BUTTON, "Second");
    ui_node* disabled_radio = add(layout, radio_group, UI_RADIO_BUTTON, "Disabled");
    check_result(layout, ui_node_set_height(second, 54));
    check_result(layout, ui_node_set_height(disabled_radio, 54));
    check_result(layout, ui_node_set_enabled(disabled_radio, 0));
    check_result(layout, ui_node_set_value(first, 1));

    ui_node* range_example = section(layout, content);
    add(layout, range_example, UI_LABEL, "SpinBox / Slider / ProgressBar");
    add(layout, range_example, UI_LABEL, "SpinBox - 2 to 200 in steps of 2");
    ui_node* spin = add(layout, range_example, UI_SPIN_BOX, nullptr);
    check_result(layout, ui_node_set_value(spin, 12));
    ui_binding_value limit = {UI_VALUE_INT};
    limit.integer = 2;
    check_result(layout, ui_node_set_property(spin, UI_PROPERTY_MINIMUM, &limit));
    check_result(layout, ui_node_set_property(spin, UI_PROPERTY_SMALL_CHANGE, &limit));
    limit.integer = 200;
    check_result(layout, ui_node_set_property(spin, UI_PROPERTY_MAXIMUM, &limit));
    add(layout, range_example, UI_LABEL, "Slider - Drag to update the ProgressBar");
    handles[SHOWCASE_SLIDER] = add(layout, range_example, UI_SLIDER, nullptr);
    check_result(layout, ui_node_set_height(handles[SHOWCASE_SLIDER], 48));
    check_result(layout, ui_node_set_value(handles[SHOWCASE_SLIDER], 35));
    add(layout, range_example, UI_LABEL, "ProgressBar - Follows the slider");
    handles[SHOWCASE_PROGRESS] = add(layout, range_example, UI_PROGRESS_BAR, nullptr);
    check_result(layout, ui_node_set_height(handles[SHOWCASE_PROGRESS], 48));
    check_result(layout, ui_node_set_value(handles[SHOWCASE_PROGRESS], 35));
    add(layout, range_example, UI_LABEL, "Fractional Slider - From -10 to 10 in steps of 0.125");
    ui_node* fine = add(layout, range_example, UI_SLIDER, nullptr);
    ui_binding_value scalar = {UI_VALUE_DOUBLE};
    scalar.number = -10;
    check_result(layout, ui_node_set_property(fine, UI_PROPERTY_MINIMUM, &scalar));
    scalar.number = 10;
    check_result(layout, ui_node_set_property(fine, UI_PROPERTY_MAXIMUM, &scalar));
    scalar.number = 0.125;
    check_result(layout, ui_node_set_property(fine, UI_PROPERTY_SMALL_CHANGE, &scalar));
    scalar.number = -1.25;
    check_result(layout, ui_node_set_property(fine, UI_PROPERTY_VALUE, &scalar));
    add(layout, range_example, UI_LABEL, "NumericBox - Edit precise values, display two places");
    ui_node* amount = add(layout, range_example, UI_TEXT_BOX, nullptr);
    ui_numeric_options numeric = {sizeof(ui_numeric_options), 1};
    numeric.display_digits = 2;
    numeric.decimal_separator = '.';
    check_result(layout, ui_decimal_parse("0.125", &numeric.step));
    check_result(layout, ui_numeric_box_configure(amount, &numeric));
    check_result(layout, ui_numeric_box_edit(amount, "1.235"));
    check_result(layout, ui_numeric_box_finish(amount, 1));
    add(layout, range_example, UI_LABEL, "Separator");
    add(layout, range_example, UI_SEPARATOR, nullptr);

    ui_node* editor_example = section(layout, content);
    add(layout, editor_example, UI_LABEL, "Label / TextBox - Click the label to focus");
    ui_node* label = add(layout, editor_example, UI_LABEL, "Click this label to focus the editor, then press F8 to select all");
    handles[SHOWCASE_EDITOR] = add(layout, editor_example, UI_TEXT_BOX, "Edit this text / 编辑");
    check_result(layout, ui_node_set_is_clear_button_enabled(handles[SHOWCASE_EDITOR], 1));
    check_result(layout, ui_node_set_anchor(label, handles[SHOWCASE_EDITOR]));
    ui_node* binding_example = section(layout, content);
    add(layout, binding_example, UI_LABEL, "TextBox - TwoWay and OneTime bindings");
    add(layout, binding_example, UI_TEXT_BLOCK, "TwoWay: edit either field to update both");
    handles[SHOWCASE_BOUND_EDITOR] = add(layout, binding_example, UI_TEXT_BOX, nullptr);
    handles[SHOWCASE_BOUND_PEER] = add(layout, binding_example, UI_TEXT_BOX, nullptr);
    add(layout, binding_example, UI_TEXT_BLOCK, "OneTime snapshot:");
    handles[SHOWCASE_SNAPSHOT] = add(layout, binding_example, UI_TEXT_BLOCK, nullptr);

    ui_node* text_inputs = section(layout, content);
    add(layout, text_inputs, UI_LABEL, "PasswordBox / TextBox");
    add(layout, text_inputs, UI_LABEL, "PasswordBox");
    add(layout, text_inputs, UI_PASSWORD_BOX, "Secret");
    add(layout, text_inputs, UI_LABEL, "TextBox (multiline)");
    ui_node* notes = add(layout, text_inputs, UI_TEXT_BOX, NULL);
    if (notes) {
        check_result(layout, ui_node_set_accepts_return(notes, 1));
        check_result(layout, ui_node_set_text(notes, "First line\n第二行"));
    }

    ui_node* image_example = section(layout, content);
    add(layout, image_example, UI_LABEL, "Image / Icon");
    ui_node* images = add(layout, image_example, UI_FLEX, nullptr);
    handles[SHOWCASE_SAMPLE_IMAGE] = add(layout, images, UI_IMAGE, nullptr);
    check_result(layout, set_fixed_width(handles[SHOWCASE_SAMPLE_IMAGE], 48));
    check_result(layout, ui_node_set_height(handles[SHOWCASE_SAMPLE_IMAGE], 48));
    check_result(layout, ui_node_set_stretch(handles[SHOWCASE_SAMPLE_IMAGE], UI_STRETCH_UNIFORM));
    ui_node* icon = add(layout, images, UI_ICON, nullptr);
    handles[SHOWCASE_SAMPLE_ICON] = icon;
    check_result(layout, set_fixed_width(icon, 48));
    check_result(layout, ui_node_set_height(icon, 48));
    check_result(layout, set_string(icon, UI_PROPERTY_SOURCE, "Settings"));
    check_result(layout, set_string(icon, UI_PROPERTY_ACCESSIBLE_NAME, "Settings"));
}

static void build_data(layout_builder* layout)
{
    ui_node** handles = layout->nodes->handles;
    ui_node* content = page(layout, "Data");
    ui_node* combo_example = section(layout, content);
    add(layout, combo_example, UI_LABEL, "ComboBox / ListItem");
    ui_node* combo = add(layout, combo_example, UI_COMBO_BOX, nullptr);
    add(layout, combo, UI_LIST_ITEM, "Alpha");
    add(layout, combo, UI_LIST_ITEM, "Beta");
    add(layout, combo, UI_LIST_ITEM, "Gamma");
    check_result(layout, ui_node_set_value(combo, 1));

    ui_node* list_example = section(layout, content);
    add(layout, list_example, UI_LABEL, "ListView / ListItem");
    ui_node* list = add(layout, list_example, UI_LIST_VIEW, nullptr);
    add(layout, list, UI_LIST_ITEM, "List Alpha");
    add(layout, list, UI_LIST_ITEM, "List Beta");
    add(layout, list, UI_LIST_ITEM, "List Gamma");
    ui_node* items_example = section(layout, content);
    add(layout, items_example, UI_LABEL, "ItemsControl");
    handles[SHOWCASE_ITEMS] = add(layout, items_example, UI_ITEMS_CONTROL, nullptr);

    ui_node* tree_example = section(layout, content);
    add(layout, tree_example, UI_LABEL, "TreeView / TreeItem");
    ui_node* tree = add(layout, tree_example, UI_TREE_VIEW, nullptr);
    ui_node* branch = add(layout, tree, UI_TREE_ITEM, "level 1, item 1");
    add(layout, branch, UI_TREE_ITEM, "level 2, item 1");
    add(layout, branch, UI_TREE_ITEM, "level 2, item 2");
    add(layout, branch, UI_TREE_ITEM, "level 2, item 3");
    check_result(layout, ui_node_set_value(branch, 1));
    ui_node* collapsed = add(layout, tree, UI_TREE_ITEM, "level 1, item 2");
    add(layout, collapsed, UI_TREE_ITEM, "level 2, item 1");
    add(layout, tree, UI_TREE_ITEM, "level 1, item 3");

    ui_node* table_example = section(layout, content);
    add(layout, table_example, UI_LABEL, "DataGrid / Border / TextBox");
    add(layout, table_example, UI_TEXT_BLOCK, "DataGrid: scroll and click a value to edit");
    ui_node* table = add(layout, table_example, UI_DATA_GRID, nullptr);
    handles[SHOWCASE_TABLE] = table;
    check_result(layout, ui_node_set_height(table, 260));
    for (unsigned i = 1; i <= 12; ++i) {
        char title[16], value[24];
        std::snprintf(title, sizeof(title), "Row %02u", i);
        std::snprintf(value, sizeof(value), "Editable value %u", i);
        ui_node* row = add(layout, table, UI_GRID, nullptr);
        const ui_grid_track columns[] = {{UI_GRID_PIXELS,90},{UI_GRID_STAR,1}};
        check_result(layout, ui_grid_set_tracks(row, NULL, 0, columns, 2));
        ui_node* badge = tag(layout, row, title);
        check_result(layout, set_fixed_width(badge, 90));
        ui_node* cell = add(layout, row, UI_TEXT_BOX, value);
        check_result(layout, ui_node_set_grid_cell(cell,0,1,1,1));
        if (i == 1) {
            handles[SHOWCASE_CELL] = cell;
        }
    }
}

static void build_overlays(layout_builder* layout)
{
    ui_node** handles = layout->nodes->handles;
    ui_node* content = page(layout, "Overlays");
    ui_node* menu_example = section(layout, content);
    add(layout, menu_example, UI_LABEL, "MenuBar / ComboBox - Open Actions");
    ui_node* menu_bar = add(layout, menu_example, UI_MENU_BAR, nullptr);
    ui_node* menu = add(layout, menu_bar, UI_COMBO_BOX, "Actions");
    handles[SHOWCASE_MENU] = menu;
    add(layout, menu, UI_LIST_ITEM, "Show dialog");
    add(layout, menu, UI_LIST_ITEM, "Show popup");

    ui_node* popup_example = section(layout, content);
    add(layout, popup_example, UI_LABEL, "Popup - Click the button to toggle");
    ui_node* show_popup = add(layout, popup_example, UI_BUTTON, "Toggle popup");
    handles[SHOWCASE_SHOW_POPUP] = show_popup;
    ui_node* popup = add(layout, popup_example, UI_POPUP, nullptr);
    handles[SHOWCASE_POPUP] = popup;
    check_result(layout, ui_node_set_anchor(popup, show_popup));
    add(layout, popup, UI_INFO_BAR, "Popup content");

    ui_node* context_example = section(layout, content);
    add(layout, context_example, UI_LABEL, "Tooltip / ContextMenu - Hover or right-click");
    ui_node* target = add(layout, context_example, UI_BUTTON, "Hover or right-click");
    handles[SHOWCASE_TARGET] = target;
    ui_node* tooltip = add(layout, context_example, UI_TOOLTIP, nullptr);
    check_result(layout, ui_node_set_anchor(tooltip, target));
    add(layout, tooltip, UI_TEXT_BLOCK, "Tooltip from an anchor reference");

    ui_node* context = add(layout, context_example, UI_CONTEXT_MENU, nullptr);
    handles[SHOWCASE_CONTEXT] = context;
    check_result(layout, ui_node_set_anchor(context, target));
    handles[SHOWCASE_CLOSE_CONTEXT] = add(layout, context, UI_BUTTON, "Close context menu");

    ui_node* dialog_example = section(layout, content);
    add(layout, dialog_example, UI_LABEL, "Dialog - Open and dismiss");
    handles[SHOWCASE_SHOW_DIALOG] = add(layout, dialog_example, UI_BUTTON, "Open modal dialog");
    ui_node* dialog = add(layout, dialog_example, UI_DIALOG, nullptr);
    handles[SHOWCASE_DIALOG] = dialog;
    add(layout, dialog, UI_TEXT_BLOCK, "Modal dialog");
    handles[SHOWCASE_CLOSE_DIALOG] = add(layout, dialog, UI_BUTTON, "Close");

    ui_node* spinner_example = section(layout, content);
    add(layout, spinner_example, UI_LABEL, "Spinner");
    ui_node* spinner = add(layout, spinner_example, UI_SPINNER, nullptr);
    check_result(layout, ui_node_set_height(spinner, 54));
    ui_node* tabs_example = section(layout, content);
    add(layout, tabs_example, UI_LABEL, "TabView / TabItem");
    ui_node* tabs = add(layout, tabs_example, UI_TAB_VIEW, nullptr);
    handles[SHOWCASE_TABS] = tabs;
    ui_node* overview = add(layout, tabs, UI_TAB_ITEM, "Overview");
    add(layout, overview, UI_TEXT_BLOCK, "First tab page");
    ui_node* details = add(layout, tabs, UI_TAB_ITEM, "Details");
    add(layout, details, UI_TEXT_BLOCK, "Second tab page");
}

}

ui_result build_showcase(ui_app* app, showcase_nodes* nodes)
{
    layout_builder layout{app, nodes, ui_app_set_window_options(app, "Sunfleck Showcase", 1000, 760)};
    ui_node* root = add(&layout, nullptr, UI_NAVIGATION_VIEW, nullptr);
    nodes->handles[SHOWCASE_PAGES] = root;
    build_theme(&layout);
    build_layout(&layout);
    build_inputs(&layout);
    build_data(&layout);
    build_overlays(&layout);
    if (layout.status == UI_OK) { check_result(&layout, sunfleck_dock_demo_build(app, root, &nodes->handles[SHOWCASE_DOCK], &nodes->handles[SHOWCASE_DOCK_RESET])); }
    return layout.status == UI_OK ? ui_app_set_root(app, root) : layout.status;
}
