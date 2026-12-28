#pragma once

#include <source_location>
#include <sunfleck/commands.hpp>
#include <sunfleck/property_model.hpp>
#include "../../dock_demo.h"

class ShowcaseModel {
public:
    explicit ShowcaseModel(sunfleck::App& app);
    // Keep each source marker directly above the field it describes.
    static constexpr auto countSource = std::source_location::current();
    sunfleck::ObservableProperty<unsigned> count{0};
    static constexpr auto sharedTextSource = std::source_location::current();
    sunfleck::ObservableProperty<std::string> sharedText{"Shared text"};

    sunfleck::ObservableProperty<int> progress{35};
    void initializeResources();
    void increment(sunfleck::Node) noexcept { count = count.value() + 1; }
    void reset(sunfleck::Node) noexcept { count = 0; }
    void applyTheme(sunfleck::Node);
    void showNotice(sunfleck::Node);
    void submitSearch(sunfleck::Node editor);
    sunfleck::RelayCommand toggle;
    void selectMenu(sunfleck::Node menu);
    void closeOverlays(sunfleck::Node);
    sunfleck_dock_demo& dockDemo() { return dock_demo_; }

private:
    sunfleck::App& app_;
    sunfleck_dock_demo dock_demo_{};
};
