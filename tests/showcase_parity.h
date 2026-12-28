#pragma once

#include <sunfleck/ui.h>
#include <stdio.h>
#include <string.h>

static inline int showcase_frames_match(ui_app* code, ui_app* fleck, uint32_t page, int scrolled)
{
    uint32_t width = 0, height = 0, other_width = 0, other_height = 0;
    const uint8_t* pixels = ui_app_pixels(code, &width, &height);
    const uint8_t* other = ui_app_pixels(fleck, &other_width, &other_height);
    if (!pixels || !other || width != other_width || height != other_height ||
        memcmp(pixels, other, (size_t)width * height * 4) != 0) {
        fprintf(stderr, "Showcase page %u differs between code and Fleck (%s).\n",
                page, scrolled ? "scrolled" : "initial");
        return 0;
    }
    return 1;
}

static inline int showcase_page_matches(ui_app* code, ui_app* fleck, uint32_t page)
{
    if (!showcase_frames_match(code, fleck, page, 0)) { return 0; }
    if (page < 1 || page > 3) { return 1; }

    /* Scroll over the section heading, outside nested lists and editors. */
    return ui_host_scroll(code, 200, 80, 4096) == UI_OK && ui_host_scroll(fleck, 200, 80, 4096) == UI_OK &&
        ui_app_poll(code, 0) == UI_OK && ui_app_poll(fleck, 0) == UI_OK &&
        showcase_frames_match(code, fleck, page, 1) &&
        ui_host_scroll(code, 200, 80, -4096) == UI_OK && ui_host_scroll(fleck, 200, 80, -4096) == UI_OK;
}
