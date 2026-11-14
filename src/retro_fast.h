#ifndef CHARMERA_RETRO_FAST_H
#define CHARMERA_RETRO_FAST_H
#include "retro_pixelizer.h"
#define RP_LUT5_BYTES 32768u
RP_API int rp_fast_lut5(uint8_t *lut,size_t bytes,const RP_Palette *palette);
RP_API int rp_fast_vyuy422(uint8_t *frame,uint32_t width,uint32_t height,
                         uint32_t stride,size_t bytes,uint32_t scale,
                         const RP_Palette *palette,const uint8_t *lut,size_t lut_bytes);
/* Two-color luminance halftone: full-range ordered thresholds, no RGB LUT. */
RP_API int rp_fast_mono_vyuy422(uint8_t *frame,uint32_t width,uint32_t height,
                              uint32_t stride,size_t bytes,uint32_t scale,
                              const RP_Palette *palette);
/* Native preview resolution. Each output pixel keeps its own luminance;
 * the two colors in a VYUY pair share averaged chroma as required by 4:2:2. */
RP_API int rp_detail_vyuy422(uint8_t *frame,uint32_t width,uint32_t height,
                           uint32_t stride,size_t bytes,const RP_Palette *palette,
                           const uint8_t *lut,size_t lut_bytes);
/* In-place LCD preview. Uses no hardware scaler, DMA or temporary allocation. */
RP_API int rp_preview_rgb565(uint8_t *frame,uint32_t width,uint32_t height,
                           uint32_t stride,size_t bytes,uint32_t scale,
                           const RP_Palette *palette,const uint8_t *lut,size_t lut_bytes);
#endif
