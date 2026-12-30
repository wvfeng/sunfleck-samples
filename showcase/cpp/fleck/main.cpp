#include "showcase_model.hpp"
#include "showcase_bindings.hpp"
#include "../../showcase_tests.h"

#include <clocale>
#include <cstdio>
#include <cstdlib>
#include <fstream>
#include <string_view>

#ifdef _WIN32
#include <windows.h>
#endif

static bool verify(sunfleck::App& app, sunfleck::FleckPage<ShowcaseModel>& page, ShowcaseModel& model)
{
    page.poll(0);
    app.activateButton();
    if (page.takeError() || model.count.value() != 1 || app.findFleckNode("count").text() != "Count: 1") {
        return false;
    }
    model.progress = 72;
    if (app.findFleckNode("slider").value() != 72 || app.findFleckNode("progress").value() != 72) {
        return false;
    }
    model.sharedText = "Updated by C++";
    if (app.findFleckNode("bound_editor").text() != "Updated by C++" ||
        app.findFleckNode("bound_peer").text() != "Updated by C++" ||
        app.findFleckNode("snapshot").text() != "Shared text") {
        return false;
    }
    const auto theme = app.findFleckNode("theme");
    theme.setValue(UI_BUILTIN_MATERIAL_3);
    app.findFleckNode("dark").setValue(1);
    model.applyTheme(theme);
    page.poll(0);

    uint32_t width = 0, height = 0;
    const auto* pixels = ui_app_pixels(app.nativeHandle(), &width, &height);
    // Sample the padding, away from the antialiased corner rim.
    const size_t background = width >= 16 && height >= 8 ? (static_cast<size_t>(height - 8) * width + width - 16) * 4 : 0;
    if (!pixels || width != 1000 || height != 760 ||
        pixels[background] != 0x17 || pixels[background + 1] != 0x12 || pixels[background + 2] != 0x1b) {
        return false;
    }

    const auto pages = app.findFleckNode("pages");
    for (uint32_t index = 0; index < 5; ++index) {
        pages.setValue(index);
        page.poll(0);
        if (index == 2 && !showcase_verify_inputs(app.nativeHandle(), app.findFleckNode("search").nativeHandle(),
                app.findFleckNode("notice").nativeHandle(), app.findFleckNode("sample_icon").nativeHandle())) {
            return false;
        }
    }
    app.activateButton();
    page.poll(0);
    return showcase_verify_navigation(app.nativeHandle(), pages.nativeHandle(), app.findFleckNode("popup").nativeHandle()) &&
        !page.takeError() && sunfleck_dock_demo_test(&model.dockDemo()) == UI_OK;
}

static int run(int argc, char** argv)
{
    const bool testing = argc == 2 && std::string_view(argv[1]) == "--test";
    const bool exporting = argc == 3 && std::string_view(argv[1]) == "--export-model";
    const bool headless = testing || exporting;
    if (argc != 1 && !headless) {
        return 1;
    }
    std::setlocale(LC_CTYPE, "");
    try {
        const ui_app_options options{sizeof(options), UI_API_VERSION,
            static_cast<uint32_t>(headless ? UI_SOFTWARE : UI_AUTO), headless ? unsigned{UI_HEADLESS} : unsigned{UI_SHOW_RENDERER}};
        sunfleck::App app(options);
        ShowcaseModel model(app);
        auto page = sunfleck::generated::load_showcase::bind(app, model);
        auto& properties = page->properties();
        const auto registerSource = [&](const char* name, std::source_location location) {
            sunfleck::detail::check(ui_model_set_property_source(
                properties.nativeHandle(), name, location.file_name(), location.line() + 1, 5));
        };
        registerSource("count", ShowcaseModel::countSource);
        registerSource("sharedText", ShowcaseModel::sharedTextSource);
        if (exporting) {
            std::ofstream file(argv[2], std::ios::binary);
            file << "{\"version\":1,\"models\":[" << properties.describe("ShowcaseModel") << "]}\n";
            file.close();
            return file.fail() ? 1 : 0;
        }
        page->load(load_showcase_with_model);
        app.setFleckSourceUri(SUNFLECK_SHOWCASE_SOURCE);
        model.initializeResources();
        app.findFleckNode("editor").setKeyHandler(UI_EVENT_DIRECT,
            [](ui_node* node, ui_node*, ui_event_phase, unsigned key, unsigned, uint32_t, void*) -> int {
                return key == UI_KEY_F8 && ui_node_select_all(node) == UI_OK;
            });
        app.openWindow();
        if (headless) {
            return verify(app, *page, model) ? 0 : 1;
        }
        page->run();
        return 0;
    } catch (const std::exception& error) {
        std::fprintf(stderr, "%s\n", error.what());
        return 1;
    }
}

#ifdef _WIN32
int WINAPI WinMain(HINSTANCE, HINSTANCE, LPSTR, int)
{
    return run(__argc, __argv);
}
#else
int main(int argc, char** argv)
{
    return run(argc, argv);
}
#endif
