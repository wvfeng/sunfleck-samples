#pragma once

#include <sunfleck/commands.hpp>
#include <sunfleck/property_model.hpp>
#include <chrono>
#include <thread>

class MainModel {
public:
    sunfleck::ObservableProperty<unsigned> count{0};
    sunfleck::AsyncRelayCommand increment;
    std::string buttonText() const { return "Increment"; }

    explicit MainModel(sunfleck::App& app)
        : increment([this, &app](const auto&, sunfleck::CancellationToken token) {
              std::this_thread::sleep_for(std::chrono::milliseconds(50));
              app.invokeAsync([this] { count = count.value() + 1; }, token).get();
          }, [this](const auto&) { return count.value() < 10; })
    {
        increment.dependsOn(count);
    }
};
