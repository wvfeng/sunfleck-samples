#include <sunfleck/fleck_page.hpp>

namespace Inventory {
class Row {
public:
    explicit Row(std::string name) : Name(std::move(name)) {}
    std::string Name;
    sunfleck::ObservableProperty<std::string> Status{"Stopped"};
    void Toggle() { Status = Status.value() == "Running" ? "Stopped" : "Running"; }
};
class Desktop {
public:
    sunfleck::ObservableProperty<std::string> Title{"Service"};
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
    desktop.Chosen.select(0);
    app.openWindow();
    if (!test) { page->run(); return 0; }
    app.poll(0);
    auto grid = app.findFleckNode("grid");
    if (grid.selectedItems().size() != 1) { return 1; }
    grid.setSelectedItems({desktop.Rows.item(1).first});
    desktop.Title = "Process";
    desktop.Rows.move(1,0);
    app.poll(0);
    return desktop.Chosen.size() == 1 && &desktop.Chosen[0] == &desktop.Rows[0] &&
           app.findFleckNode("title").text() == "Process" ? 0 : 2;
}
