#pragma once

#include "dock_demo.h"
#include <string.h>

/* Exercise the bound editor command via Enter, including an empty submission. */
static inline int showcase_verify_inputs(ui_app* app, ui_node* editor, ui_node* notice, ui_node* icon)
{
    ui_binding_value source;
    if (ui_node_get_property(icon, UI_PROPERTY_SOURCE, &source) != UI_OK ||
        !source.string || strcmp(source.string, "Settings") != 0 ||
        ui_host_focus(app, 1) != UI_OK || ui_node_focus(editor) != UI_OK) {
        return 0;
    }
    const char* queries[] = {"Sunfleck", ""};
    const char* expected[] = {"Sunfleck", "Type a search term and press Enter."};
    for (unsigned i = 0; i < 2; ++i) {
        char text[64];
        uint32_t size = sizeof(text);
        if (ui_node_set_text(editor, queries[i]) != UI_OK ||
            ui_host_key_event(app, UI_HOST_ACTIVATE, 0) != UI_OK ||
            ui_node_get_text(notice, text, &size) != UI_OK || strcmp(text, expected[i]) != 0) {
            return 0;
        }
    }
    return 1;
}

/* Activating a tab, unlike directly assigning Value, runs the navigation command. */
static inline int showcase_verify_navigation(ui_app* app, ui_node* pages, ui_node* popup)
{
    ui_node* dock_tab = NULL;
    uint32_t value = 0;
    return ui_node_get_value(popup, &value) == UI_OK && value == 1 &&
        ui_node_get_child(pages, UI_LOGICAL_TREE, 5, &dock_tab) == UI_OK &&
        ui_node_focus(dock_tab) == UI_OK &&
        ui_host_key_event(app, UI_HOST_ACTIVATE, 0) == UI_OK &&
        ui_app_poll(app, 0) == UI_OK &&
        ui_node_get_value(pages, &value) == UI_OK && value == 5 &&
        ui_node_get_value(popup, &value) == UI_OK && value == 0;
}

static inline ui_result sunfleck_dock_demo_test(sunfleck_dock_demo* demo)
{
    ui_dock_item *explorer = NULL, *output = NULL;
    uint32_t enabled = 0;
    ui_dock_state state;
    if (ui_node_get_enabled(demo->buttons[5], &enabled) != UI_OK || enabled ||
        ui_dock_find(demo->dock, "dock_explorer", &explorer) != UI_OK ||
        ui_dock_find(demo->dock, "dock_output", &output) != UI_OK) {
        return UI_ERROR_INVALID_STATE;
    }
    sunfleck_dock_demo_action(demo->buttons[2], demo);
    if (demo->status != UI_OK || ui_dock_auto_hide(output, UI_DOCK_BOTTOM) != UI_OK) {
        return UI_ERROR_INVALID_STATE;
    }
    sunfleck_dock_demo_action(demo->buttons[4], demo);
    if (demo->status != UI_OK || ui_node_get_enabled(demo->buttons[5], &enabled) != UI_OK || !enabled) {
        return UI_ERROR_INVALID_STATE;
    }
    /* Exercise both a directly auto-hidden tool and a hidden one that resumes auto-hide. */
    if (ui_dock_hide(output) != UI_OK) { return UI_ERROR_INVALID_STATE; }
    sunfleck_dock_demo_action(demo->buttons[3], demo);
    if (demo->status != UI_OK ||
        ui_dock_get_state(explorer, &state) != UI_OK || state != UI_DOCK_DOCKED ||
        ui_dock_get_state(output, &state) != UI_OK || state != UI_DOCK_DOCKED) {
        return UI_ERROR_INVALID_STATE;
    }
    sunfleck_dock_demo_action(demo->buttons[5], demo);
    if (demo->status != UI_OK ||
        ui_dock_get_state(explorer, &state) != UI_OK || state != UI_DOCK_AUTO_HIDDEN ||
        ui_dock_get_state(output, &state) != UI_OK || state != UI_DOCK_AUTO_HIDDEN) {
        return UI_ERROR_INVALID_STATE;
    }
    sunfleck_dock_demo_action(demo->buttons[0], demo);
    return demo->status;
}
