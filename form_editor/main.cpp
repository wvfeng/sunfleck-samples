#include <sunfleck/choice.hpp>
#include <sunfleck/date_picker.hpp>
#include <sunfleck/numeric_box.hpp>
#include "page.hpp"

using namespace std::chrono;
using sunfleck::decimal;

struct Quote {
    uint64_t service;
    year_month_day start, end;
    decimal rate;
    uint32_t units;
};

struct Form {
    sunfleck::EditableChoice choice;
    sunfleck::DatePicker start;
    sunfleck::Calendar end;
    sunfleck::NumericBox rate;
    sunfleck::Node units, status, summary;
    Quote saved;

    void revert() {
        choice.select(saved.service);
        start.select(saved.start);
        end.select(saved.end);
        rate.edit(saved.rate.toString().c_str());
        rate.tryCommit();
        units.setValue(saved.units);
        status.setText("Editing last saved values.");
    }

    void save() {
        if (!choice.tryCommit() || !start.tryCommit() || !end.tryCommit() || !rate.tryCommit() ||
            rate.value()->round(2) != rate.value()) {
            status.setText("Confirm the service and dates. Use a rate with at most two decimal places.");
            return;
        }
        const int count = int((sys_days(*end.value()) - sys_days(*start.value())).count()) + 1;
        if (count <= 0) {
            status.setText("End date must be on or after the start date.");
            return;
        }
        saved = {choice.selectedIdentity(), *start.value(), *end.value(), *rate.value(), units.value()};
        const auto total = saved.rate.mulExact(decimal(count)).mulExact(decimal(saved.units));
        const auto cents = total.mulExact(decimal(100)).toUInt();
        const auto amount = std::to_string(cents / 100) + "." +
                            (cents % 100 < 10 ? "0" : "") + std::to_string(cents % 100);
        summary.setText((choice.text() + "  /  " + std::to_string(count) + " days x " +
                         std::to_string(saved.units) + " units  /  USD " + amount).c_str());
        status.setText("Quote saved for this session.");
    }
};

int main(int argc, char** argv)
{
    const bool test = argc > 1 && std::string_view(argv[1]) == "--test";
    sunfleck::App app(UI_SOFTWARE, test);
    app.loadFleck(layout);
    sunfleck::PropertyModel services(app);
    services.enableTextCollection();
    const char* names[] = {"Storage", "Compute", "Backup"};
    services.spliceItems(0, 0, names);
    auto find = [&](const char* id) { return app.findFleckNode(id); };
    const sunfleck::DatePickerOptions dates{.nullable = false};
    sunfleck::DatePicker start(app, dates);
    const auto today = *start.value();
    Form form{sunfleck::EditableChoice(app, services), start, sunfleck::Calendar(app, dates),
              sunfleck::NumericBox(find("rate")), find("units"), find("status"), find("summary"),
              {services.item(0).first, today, year_month_day(sys_days(today) + days(6)), decimal("12.50"), 2}};
    find("service").append(form.choice.root());
    find("start").append(form.start.root());
    find("end").append(form.end.root());
    find("save").setAction([](ui_node*, void* data) noexcept { static_cast<Form*>(data)->save(); }, &form);
    find("cancel").setAction([](ui_node*, void* data) noexcept { static_cast<Form*>(data)->revert(); }, &form);
    form.revert();
    app.openWindow();
    if (!test) { app.run(); return 0; }
    app.poll(0);
    form.choice.query("Compute");
    form.start.edit("2024-02-28");
    form.end.edit("2024-02-29");
    form.rate.edit("0.10");
    if (!form.choice.tryCommit() || !form.start.tryCommit() || !form.end.tryCommit() || !form.rate.tryCommit()) return 3;
    auto* host = app.nativeHandle();
    if (ui_host_focus(host, 1) != UI_OK) return 4;
    app.poll(0);
    const auto button = find("save").toWindow({18, 18});
    if (ui_host_pointer(host, UI_POINTER_DOWN, int(button.x), int(button.y)) != UI_OK ||
        ui_host_pointer(host, UI_POINTER_UP, int(button.x), int(button.y)) != UI_OK) return 5;
    if (form.choice.text() != "Compute" || !form.summary.text().ends_with("0.40")) return 1;
    form.rate.edit("0.125");
    form.save();
    form.revert();
    if (form.rate.value() != decimal("0.10")) return 6;
    form.end.edit("2024-02-27");
    form.save();
    form.revert();
    return form.end.value() == year(2024)/February/29 && form.rate.value() == decimal("0.10") ? 0 : 2;
}
