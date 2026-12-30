#include <sunfleck/ui.hpp>
#include <cstdio>
#include "page.hpp"

struct Confirmation {
    sunfleck::Window window;
    sunfleck::Node stay, leave, status;
    uint64_t pending = 0;

    void complete(ui_close_decision decision) {
        const auto request = pending;
        pending = 0;
        stay.setEnabled(false);
        leave.setEnabled(false);
        status.setText("Close cancelled. Draft retained.");
        window.completeClose(request, decision);
    }
};

int main(int argc, char** argv)
{
    const bool test = argc > 1 && std::string_view(argv[1]) == "--test";
    sunfleck::App app(UI_SOFTWARE, test);
    app.loadFleck(layout);
    auto find = [&](const char* id) { return app.findFleckNode(id); };
    auto field = find("draft"), pad = find("pad"), drop = find("drop");
    auto pointer = find("pointer"), feedback = find("feedback");
    find("root").setKeyHandler(UI_EVENT_PREVIEW, [](ui_node*, ui_node*, ui_event_phase,
            unsigned key, unsigned, uint32_t, void* context) -> int {
        if (key != UI_KEY_F8) return 0;
        auto& input = *static_cast<sunfleck::Node*>(context);
        input.focus();
        input.selectAll();
        return 1;
    }, &field);
    for (auto event : {UI_FOCUS_GAINED, UI_FOCUS_LOST}) {
        field.setFocusHandler(event, UI_EVENT_DIRECT, [](ui_node*, ui_node*, ui_focus_action action,
                ui_event_phase, ui_node*, void* context) {
            ui_node_set_text(static_cast<ui_node*>(context),
                action == UI_FOCUS_GAINED ? "Draft has focus" : "Draft lost focus");
            return 0;
        }, find("focus").nativeHandle());
    }
    for (auto event : {UI_POINTER_DOWN, UI_POINTER_MOVE, UI_POINTER_CAPTURE_LOST}) {
        pad.setPointerHandler(event, UI_EVENT_DIRECT, [](ui_node* node, ui_node*, ui_pointer_action action,
                ui_event_phase, int32_t x, int32_t y, void* context) {
            auto* label = static_cast<ui_node*>(context);
            if (action == UI_POINTER_DOWN) {
                if (ui_node_capture_pointer(node) != UI_OK) return 0;
                ui_node_set_text(label, "Pointer captured");
                return 1;
            }
            int captured = 0;
            if (action == UI_POINTER_CAPTURE_LOST) {
                ui_node_set_text(label, "Capture released");
            } else if (ui_node_has_pointer_capture(node, &captured) == UI_OK && captured) {
                char position[80];
                std::snprintf(position, sizeof(position), "Dragging at %d, %d", int(x), int(y));
                ui_node_set_text(label, position);
            }
            return 0;
        }, pointer.nativeHandle());
    }
    drop.setDragFeedbackHandler(UI_DROP_TEXT | UI_DROP_FILES, [](ui_node*, ui_drag_action action, ui_drop_kind,
            int32_t, int32_t, uint32_t effects, const ui_drop_data* data, void* context) {
        const bool copy = effects & UI_DROP_EFFECT_COPY;
        const char* message = copy ? "Release to copy" : "Copy unavailable";
        if (action == UI_DRAG_LEAVE) message = "Drag cancelled";
        if (action == UI_DRAG_DROP && copy && data)
            message = data->kind == UI_DROP_TEXT ? data->text : data->paths[0];
        ui_node_set_text(static_cast<ui_node*>(context), message);
        return copy ? UI_DROP_EFFECT_COPY : UI_DROP_EFFECT_NONE;
    }, feedback.nativeHandle());

    Confirmation close{app.currentWindow(), find("stay"), find("leave"), find("status")};
    close.window.setClosingHandler([](ui_window*, ui_close_reason, uint64_t request, void* context) {
        auto& state = *static_cast<Confirmation*>(context);
        state.pending = request;
        state.stay.setEnabled(true);
        state.leave.setEnabled(true);
        state.status.setText("Discard the draft and close?");
        return UI_CLOSE_DEFER;
    }, &close);
    auto finish = [](ui_node* node, void* context) noexcept {
        auto& state = *static_cast<Confirmation*>(context);
        state.complete(node == state.stay.nativeHandle() ? UI_CLOSE_CANCEL : UI_CLOSE_ALLOW);
    };
    close.stay.setAction(finish, &close);
    close.leave.setAction(finish, &close);
#ifdef _WIN32
    if (!test) {
        close.window.setStateHandler([](ui_window*, uint32_t, const ui_window_state* state, void* context) {
            char info[96];
            std::snprintf(info, sizeof(info), "%u x %u px  /  %u DPI  /  %s",
                state->client_width, state->client_height, state->dpi,
                state->display == UI_WINDOW_MAXIMIZED ? "Maximized" :
                state->display == UI_WINDOW_MINIMIZED ? "Minimized" : "Normal");
            ui_node_set_text(static_cast<ui_node*>(context), info);
        }, find("window").nativeHandle());
    }
#endif
    app.openWindow();
    if (!test) { app.run(); return 0; }
    auto* host = app.nativeHandle();
    if (ui_host_resize(host, 660, 600, 96) != UI_OK || ui_host_focus(host, 1) != UI_OK) return 1;
    app.poll(0);
    if (!app.hostKeyDown(UI_KEY_F8) || !field.hasFocus()) return 2;
    auto p = pad.toWindow({18, 18});
    if (ui_host_pointer(host, UI_POINTER_DOWN, int(p.x), int(p.y)) != UI_OK ||
        ui_host_pointer(host, UI_POINTER_MOVE, -8, 100) != UI_OK ||
        !pad.hasPointerCapture() || pointer.text() != "Dragging at -8, 100") return 3;
    if (ui_host_pointer(host, UI_POINTER_UP, -8, 100) != UI_OK || pad.hasPointerCapture()) return 4;
    app.poll(0);
    auto d = drop.toWindow({18, 18});
    ui_drop_data data{UI_DROP_TEXT, "Sample"};
    app.hostDrag(UI_DRAG_ENTER, int(d.x), int(d.y), data.kind);
    app.hostDrag(UI_DRAG_DROP, int(d.x), int(d.y), data.kind, UI_DROP_EFFECT_COPY, &data);
    if (feedback.text() != "Sample") {
        std::fprintf(stderr, "Drop failed at %d, %d: %s\n", int(d.x), int(d.y), feedback.text().c_str());
        return 5;
    }
    close.window.requestClose();
    if (!close.pending) return 6;
    app.poll(0);
    auto button = close.stay.toWindow({18, 18});
    if (ui_host_pointer(host, UI_POINTER_DOWN, int(button.x), int(button.y)) != UI_OK ||
        ui_host_pointer(host, UI_POINTER_UP, int(button.x), int(button.y)) != UI_OK || close.pending) return 7;
    return field.text() == "Replace this draft" ? 0 : 7;
}
