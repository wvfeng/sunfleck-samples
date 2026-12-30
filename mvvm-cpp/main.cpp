#include <sunfleck/decimal.hpp>
#include <sunfleck/fleck_page.hpp>

namespace Inventory {
class Row {
public:
    explicit Row(std::string name) : Name(std::move(name)) {}
    std::string Name;
    sunfleck::ObservableProperty<sunfleck::decimal> Price{sunfleck::decimal("10.00")};
    sunfleck::ObservableProperty<std::string> Status{"Stopped"};
    void Toggle() { Status = Status.value() == "Running" ? "Stopped" : "Running"; }
};
class Desktop {
public:
    sunfleck::ObservableProperty<std::string> Title{"Service"};
    sunfleck::ObservableProperty<std::string> CurrentName{"Database"};
    sunfleck::ObservableCollection<Row> Rows;
    sunfleck::SelectionCollection<Row> Chosen{Rows};
};
}
#include "inventory.hpp"

int main(int argc, char** argv)
{
    const bool test = argc > 1 && std::string_view(argv[1]) == "--test";
    sunfleck::App app(UI_SOFTWARE,test);
    Inventory::Desktop desktop;
    desktop.Rows.emplaceBack("db","Database");
    auto page = sunfleck::generated::inventory::load(app,desktop);
    desktop.Rows.emplaceBack("api","API");
    desktop.Rows[1].Price = sunfleck::decimal("2.00");
    for (int i = 1; i <= 60; ++i) {
        auto key = std::to_string(i);
        desktop.Rows.emplaceBack(key, "Worker " + key);
        desktop.Rows[i + 1].Price = sunfleck::decimal(i + 10);
    }
    desktop.Chosen.select(0);
    auto grid = app.findFleckNode("grid");
    struct Navigation {
        sunfleck::Node grid, status;
        void locate() const {
            const auto selected = grid.selectedItems();
            if (!selected.empty()) grid.revealItem(selected.front(), 3);
            status.setText(selected.empty() ? "Select a service first." : "Located selected service.");
        }
    } navigation{grid, app.findFleckNode("status")};
    app.findFleckNode("sort").setAction([](ui_node*, void* context) noexcept {
        static_cast<Navigation*>(context)->grid.sortColumn(3);
    }, &navigation);
    app.findFleckNode("locate").setAction([](ui_node*, void* context) noexcept {
        static_cast<Navigation*>(context)->locate();
    }, &navigation);
    app.openWindow();
    if (!test) { page->run(); return 0; }
    app.poll(0);
    auto title = app.findFleckNode("title");
    title.focus();
    if (ui_host_focus(app.nativeHandle(), 1) != UI_OK) { return 1; }
    app.poll(0);
    ui_host_text_state edit{sizeof(ui_host_text_state), 1};
    if (ui_host_text_read(app.nativeHandle(), &edit) != UI_OK || !edit.active ||
        ui_host_text_update(app.nativeHandle(), edit.session, edit.revision, "Name", 4, 4, 4, 0) != UI_OK ||
        desktop.Title.value() != "Name") { return 2; }

    auto cell = [&](uint32_t row, uint32_t column) {
        return grid.child(UI_VISUAL_TREE, row).child(UI_VISUAL_TREE, 0).child(UI_VISUAL_TREE, column);
    };
    auto clickCell = [&](uint32_t row, uint32_t column) {
        const auto point = cell(row, column).toWindow({18, 18});
        const int x = static_cast<int>(point.x), y = static_cast<int>(point.y);
        if (ui_host_pointer(app.nativeHandle(), UI_POINTER_DOWN, x, y) != UI_OK ||
            ui_host_pointer(app.nativeHandle(), UI_POINTER_UP, x, y) != UI_OK) { return false; }
        app.poll(0);
        return true;
    };
    const auto selected = grid.selectedItems();
    app.findFleckNode("current").focus();
    app.hostKeyDown(UI_KEY_DOWN);
    app.poll(0);
    if (desktop.CurrentName.value() != "API" || grid.selectedItems() != selected) return 12;
    if (selected.size() != 1 || selected[0] != desktop.Rows.item(0).first) { return 3; }
    if (!clickCell(1, 2) || desktop.Rows[1].Status.value() != "Running" || cell(1, 1).text() != "Running" ||
        app.findFleckNode("currentStatus").text() != "Running" ||
        desktop.Rows[0].Status.value() != "Stopped" || grid.selectedItems() != selected) { return 4; }
    if (!clickCell(1, 0) || desktop.Chosen.size() != 2 || !clickCell(1, 0)) { return 5; }
    desktop.Title = "Process";
    desktop.Rows.move(1,0);
    app.poll(0);
    if (!clickCell(0, 2) || desktop.Rows[0].Status.value() != "Stopped" || cell(0, 1).text() != "Stopped" ||
        desktop.Rows[1].Status.value() != "Stopped" || grid.selectedItems() != selected ||
        desktop.Chosen.size() != 1 || &desktop.Chosen[0] != &desktop.Rows[1]) { return 6; }
    grid.setSelectedItems({});
    app.poll(0);
    if (desktop.Chosen.size() != 0 || title.text() != "Process") return 7;
    auto price = cell(0, 3);
    price.focus();
    app.poll(0);
    if (ui_host_text_read(app.nativeHandle(), &edit) != UI_OK || !edit.active ||
        ui_host_text_update(app.nativeHandle(), edit.session, edit.revision, "3", 1, 1, 1, 0) != UI_OK) return 10;
    price.finishCellEdit(true);
    if (desktop.Rows[0].Price.value() != sunfleck::decimal(3)) return 11;
    desktop.Chosen.select(61);
    app.poll(0);
    grid.sortColumn(3);
    app.poll(0);
    if (cell(0, 0).text() != "API" || cell(1, 0).text() != "Database") return 8;
    navigation.locate();
    app.poll(0);
    return grid.revealStatus() == UI_REVEAL_COMPLETED && grid.realizedItem(desktop.Rows.item(61).first, 3) ? 0 : 9;
}
