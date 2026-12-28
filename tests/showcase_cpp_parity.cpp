#include "showcase.h"
#include "showcase_model.hpp"
#include "showcase_bindings.hpp"

#include "showcase_parity.h"

int main()
{
    using sunfleck::detail::check;
    const ui_app_options options{sizeof(options), UI_API_VERSION, UI_SOFTWARE, UI_HEADLESS};
    sunfleck::App code(options), fleck(options);

    showcase_nodes codeNodes{};
    showcase_state codeDemo{};
    check(build_showcase(code.nativeHandle(), &codeNodes));
    check(showcase_connect(&codeDemo, code.nativeHandle(), &codeNodes));

    ShowcaseModel model(fleck);
    auto page = sunfleck::generated::load_showcase::load(fleck, model);
    model.initializeResources();

    code.openWindow();
    fleck.openWindow();
    check(ui_app_set_reduced_motion(code.nativeHandle(), 1));
    check(ui_app_set_reduced_motion(fleck.nativeHandle(), 1));
    const auto fleckPages = fleck.findFleckNode("pages");
    for (uint32_t index = 0; index < 6; ++index) {
        check(ui_node_set_value(codeNodes.handles[SHOWCASE_PAGES], index));
        check(ui_node_set_value(fleckPages.nativeHandle(), index));
        code.poll(0);
        page->poll(0);

        if (!showcase_page_matches(code.nativeHandle(), fleck.nativeHandle(), index)) {
            return 1;
        }
    }
    return 0;
}
