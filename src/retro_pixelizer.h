#ifndef CHARMERA_RETRO_PIXELIZER_H
#define CHARMERA_RETRO_PIXELIZER_H
#include <stdint.h>
#include <stddef.h>
#ifdef _WIN32
#define RP_API __declspec(dllexport)
#else
#define RP_API
#endif

#define RP_CACHE_BYTES 262144u
#define RP_MAX_PALETTE 64u

typedef struct {
    uint8_t *data;
    uint32_t width, height, stride;
    size_t bytes;
} RP_Image;

typedef struct {
    uint32_t count;
    uint8_t rgb[RP_MAX_PALETTE][3];
} RP_Palette;

/* Reduced RGB888 frame, opaque pixels, disjoint writable cache and image.
 * Caller downsamples first and enlarges the result using nearest-neighbor.
 * Cache may be NULL for exact-distance search without upstream's 6-bit cache.
 * If supplied, cache is reset for each frame to avoid frame-history artifacts.
 * Returns 0 on success, -1 for invalid arguments. No allocator, floats or I/O.
 * This file does not install a camera hook or write firmware.
 */
RP_API int rp_bayer_rgb888(RP_Image *image, const RP_Palette *palette,
                         uint8_t *cache, size_t cache_bytes, uint32_t matrix_size);
#endif
