/* Experimental RAM plugin. No Flash commands, no file I/O, no OS changes. */
#include "retro_fast.h"
#if !defined(PLUGIN_STATE) && !defined(PERMANENT_PAYLOAD)
#error PLUGIN_STATE must lie within the owned RAM allocation
#endif
typedef struct {
    uint32_t magic,capture_count,preview_count,last_capture_result;
    uint32_t capture_work,preview_work,last_capture_frame,last_preview_frame;
    uint32_t capture_busy,preview_busy,last_preview_result,reserved;
    uint32_t alloc_count,alloc_failures,last_alloc_bytes,last_alloc_pointer;
    uint32_t capture_ticks,preview_ticks,benchmark_ticks,scratch_guard_ok;
    uint32_t capture_cpsr,preview_cpsr,capture_os_lock,preview_os_lock;
    uint32_t last_capture_mode,last_preview_mode,poster_capture_count,moss_capture_count;
    uint32_t poster_benchmark_ticks,moss_benchmark_ticks;
    uint32_t green_capture_count,green_benchmark_ticks;
    uint32_t osd_count,last_osd_frame;
} State;
#ifdef PERMANENT_PAYLOAD
static State state_storage __attribute__((section(".data.state")))={0};
static volatile State *const state=&state_storage;
#else
static volatile State *const state=(volatile State *)(uintptr_t)PLUGIN_STATE;
#endif
#define SCRATCH_BYTES 0x110000u
static const RP_Palette poster={8,{
    {0x13,0x00,0x14},{0x0c,0x5e,0x64},{0x42,0x97,0x9e},{0x9f,0xbf,0xc1},
    {0xff,0xff,0xeb},{0xf5,0xd2,0xce},{0xd6,0x8b,0x3f},{0xc3,0x41,0x35}
}};
static const RP_Palette moss={8,{
    {0x3c,0x1c,0x2c},{0x34,0x3c,0x4c},{0x4c,0x64,0x64},{0x8c,0xa4,0x8c},
    {0xd4,0xd4,0xa4},{0xcc,0x9c,0x4c},{0xb4,0x5c,0x2c},{0x84,0x24,0x34}
}};
static const RP_Palette green={2,{{0x0e,0x1c,0x02},{0xec,0xfb,0xce}}};
static uint32_t current_style(void){
    uint32_t mode=*(volatile uint8_t *)0x10fbc5;
    return mode>=12 && mode<=17?mode-12:0u;
}
static const RP_Palette *style_palette(uint32_t style){return style?&moss:&poster;}
static const uint8_t *style_lut(uint32_t style){return (const uint8_t *)(uintptr_t)state->capture_work+style*RP_LUT5_BYTES;}
static int apply_style(uint8_t *frame,uint32_t selection,uint32_t preview){
    uint32_t w=preview?160:800,h=preview?80:600,scale=preview?2:selection>=3?4:2;
    uint32_t style=selection%3;
    if(preview && selection<3)return rp_detail_vyuy422(frame,w,h,w*2,w*h*2,
        style==2?&green:style_palette(style),style==2?0:style_lut(style),style==2?0:RP_LUT5_BYTES);
    if(style==2)return rp_fast_mono_vyuy422(frame,w,h,w*2,w*h*2,scale,&green);
    return rp_fast_vyuy422(frame,w,h,w*2,w*h*2,scale,style_palette(style),style_lut(style),RP_LUT5_BYTES);
}
static void *allocate(uint32_t bytes) { return ((void *(*)(uint32_t))0x544)(bytes); }
static void release(uint32_t p) { if(p)((void (*)(void *))0x560)((void *)(uintptr_t)p); }
static uint32_t ticks(void){return ((uint32_t (*)(void))0x906b8)();}
static uint32_t cpsr(void){uint32_t v;__asm__ volatile("mrs %0, cpsr":"=r"(v));return v;}

__attribute__((section(".text.plugininit")))
uint32_t plugin_init(void) {
    if(state->magic==0x38585052 && state->capture_work)return 0x38;
    state->magic=0;state->capture_busy=0;state->preview_busy=0;
    state->capture_count=0;state->preview_count=0;
    state->last_capture_frame=0;state->last_preview_frame=0;state->reserved=0;
    state->alloc_count=0;state->alloc_failures=0;state->last_alloc_bytes=0;state->last_alloc_pointer=0;
    state->capture_ticks=0;state->preview_ticks=0;state->benchmark_ticks=0;state->scratch_guard_ok=0;
    state->capture_cpsr=0;state->preview_cpsr=0;state->capture_os_lock=0;state->preview_os_lock=0;
    state->last_capture_mode=0;state->last_preview_mode=0;state->poster_capture_count=0;state->moss_capture_count=0;
    state->poster_benchmark_ticks=0;state->moss_benchmark_ticks=0;
    state->green_capture_count=0;state->green_benchmark_ticks=0;
    state->osd_count=0;state->last_osd_frame=0;
    state->preview_work=0;
    state->capture_work=(uint32_t)(uintptr_t)allocate(2*RP_LUT5_BYTES);
    if(!state->capture_work)return 0xe1;
    if(rp_fast_lut5((uint8_t *)(uintptr_t)state->capture_work,RP_LUT5_BYTES,&poster) ||
       rp_fast_lut5((uint8_t *)(uintptr_t)state->capture_work+RP_LUT5_BYTES,RP_LUT5_BYTES,&moss)){
        release(state->capture_work);state->capture_work=0;return 0xe2;
    }
    state->last_capture_result=0xffffffff;state->last_preview_result=0xffffffff;
    state->magic=0x38585052;return 0x38;
}

uint32_t plugin_release(void) {
    /* Caller must remove hooks and stop preview/capture before invoking. */
    if(state->magic!=0x38585052)return 0;
    release(state->capture_work);release(state->preview_work);
    state->capture_work=0;state->preview_work=0;state->magic=0;return 0;
}

void plugin_capture(uint8_t *frame) {
    uint32_t started,style=current_style();
    if(state->magic!=0x38585052 || state->capture_busy)return;
    state->capture_busy=1;state->last_capture_frame=(uint32_t)(uintptr_t)frame;
    state->last_capture_mode=12+style;
    state->capture_cpsr=cpsr();state->capture_os_lock=*(volatile uint8_t *)0x1a2089;
    started=ticks();
    if((uintptr_t)frame>=0x20a2b8 && (uintptr_t)frame<=0x800000-SCRATCH_BYTES){
        uint32_t *guard=(uint32_t *)(frame+SCRATCH_BYTES-16);
        state->scratch_guard_ok=(guard[0]==0xa5a5a5a5 && guard[1]==0xa5a5a5a5 && guard[2]==0xa5a5a5a5 && guard[3]==0xa5a5a5a5);
        state->last_capture_result=(uint32_t)apply_style(frame,style,0);
    }
    else state->last_capture_result=0xfffffffe;
    state->capture_ticks=ticks()-started;
    if(style%3==2)state->green_capture_count++;
    else if(style%3)state->moss_capture_count++;else state->poster_capture_count++;
    state->capture_count++;state->capture_busy=0;
}

void plugin_osd_label(uint16_t *frame) {
    /* Final RGB565 plane, after native borders/icons, not the photo buffer.
     * Only registered full-screen canvases in this firmware profile qualify. */
    static const uint8_t font[5][10]={
        {33,33,33,33,63,33,33,33,33,33},
        {32,32,32,32,32,32,32,32,32,63},
        {12,28,12,12,12,12,12,12,12,30},
        {30,33,1,1,2,4,8,16,32,63},
        {62,1,1,1,14,1,1,1,33,30}};
    uint32_t i,x,y,mode=*(volatile uint8_t *)0x10fbc5,valid=0;
    uint32_t count=*(volatile uint16_t *)0x10fbcc,selection,number;
    uint32_t screen=*(volatile uint16_t *)0x110d1e;
    if(state->magic!=0x38585052 || mode<12 || mode>17 || count>8 ||
       (screen!=0x101 && screen!=0x102) ||
       (uintptr_t)frame<0x20a2b8 || (uintptr_t)frame>0x800000-25600)return;
    for(i=0;i<count;i++){
        volatile uint32_t *d=(volatile uint32_t *)(uintptr_t)(0x10fc20+i*24);
        if(d[0]+d[1]==(uint32_t)(uintptr_t)frame)valid=1;
    }
    if(!valid)return;
    selection=mode-12;number=selection%3+2;
    for(y=0;y<14;y++)for(x=0;x<20;x++){
        uint16_t color=0;
        if(y>=2 && y<12 && x>=2 && x<18){
            uint32_t column=x-2,glyph=column/8;
            uint32_t character=glyph?number:selection>=3?1:0;
            if(column%8<6 && (font[character][y-2]&(32>>(column%8))))color=selection>=3?0xffe0:0xffff;
        }
        frame[(y+59)*160+x+2]=color;
    }
    state->osd_count++;state->last_osd_frame=(uint32_t)(uintptr_t)frame;
}

void plugin_preview(uint8_t *frame) {
    uint32_t started,style=current_style();
    if(state->magic!=0x38585052 || state->preview_busy)return;
    state->preview_busy=1;state->last_preview_frame=(uint32_t)(uintptr_t)frame;
    state->last_preview_mode=12+style;
    state->preview_cpsr=cpsr();state->preview_os_lock=*(volatile uint8_t *)0x1a2089;started=ticks();
    if((uintptr_t)frame>=0x20a2b8 && (uintptr_t)frame<=0x800000-25600) {
        state->last_preview_result=(uint32_t)apply_style(frame,style,1);
    } else state->last_preview_result=0xfffffffe;
    state->preview_ticks=ticks()-started;state->preview_count++;state->preview_busy=0;
}

void plugin_preview_rgb565(uint8_t *frame) {
    uint32_t i,valid=0,mode=*(volatile uint8_t *)0x10fbc5,selection,style,started;
    uint32_t count=*(volatile uint16_t *)0x10fbcc;
    if(state->magic!=0x38585052 || state->preview_busy || mode<12 || mode>17 || count>8 ||
       (uintptr_t)frame<0x20a2b8 || (uintptr_t)frame>0x800000-25600)return;
    for(i=0;i<count;i++){
        volatile uint32_t *d=(volatile uint32_t *)(uintptr_t)(0x10fc20+i*24);
        if(d[0]+d[1]==(uint32_t)(uintptr_t)frame)valid=1;
    }
    if(!valid)return;
    selection=mode-12;style=selection%3;
    state->preview_busy=1;state->last_preview_frame=(uint32_t)(uintptr_t)frame;state->last_preview_mode=mode;
    state->preview_cpsr=cpsr();state->preview_os_lock=*(volatile uint8_t *)0x1a2089;started=ticks();
    state->last_preview_result=(uint32_t)rp_preview_rgb565(frame,160,80,320,25600,selection<3?1:2,
        style==2?&green:style_palette(style),style==2?0:style_lut(style),style==2?0:RP_LUT5_BYTES);
    state->preview_ticks=ticks()-started;state->preview_count++;state->preview_busy=0;
}

uint32_t plugin_benchmark(void){
    uint32_t i,style,seed=38,started,result=0,elapsed;uint32_t *p;
    if(state->magic!=0x38585052)return 0xe3;
    p=allocate(SCRATCH_BYTES);if(!p)return 0xe4;
    state->benchmark_ticks=0;state->reserved=0;
    state->poster_benchmark_ticks=state->moss_benchmark_ticks=state->green_benchmark_ticks=0;
    for(style=0;style<6;style++){
        for(i=0;i<960000/4;i++){seed=seed*1664525u+1013904223u;p[i]=seed;}
        for(i=0;i<4;i++)p[SCRATCH_BYTES/4-4+i]=0xa5a5a5a5;
        started=ticks();
        result|=(uint32_t)apply_style((uint8_t *)p,style,0);
        elapsed=ticks()-started;
        if(style%3==2){if(elapsed>state->green_benchmark_ticks)state->green_benchmark_ticks=elapsed;}
        else if(style%3){if(elapsed>state->moss_benchmark_ticks)state->moss_benchmark_ticks=elapsed;}
        else if(elapsed>state->poster_benchmark_ticks)state->poster_benchmark_ticks=elapsed;
        if(elapsed>state->benchmark_ticks)state->benchmark_ticks=elapsed;
        started=ticks();result|=(uint32_t)apply_style((uint8_t *)p,style,1);elapsed=ticks()-started;
        if(elapsed>state->reserved)state->reserved=elapsed;
        for(i=0;i<4;i++)if(p[SCRATCH_BYTES/4-4+i]!=0xa5a5a5a5)result=1;
    }
    for(i=0;i<4;i++)if(p[SCRATCH_BYTES/4-4+i]!=0xa5a5a5a5)result=1;
    release((uint32_t)(uintptr_t)p);return result?0xe5:0x38;
}

#ifdef PERMANENT_PAYLOAD
/* Runtime addresses are fixed only for the hash-matched firmware profile.
 * Internal symbol pointers are relocated by the boot loader after SPI read.
 */
__attribute__((naked)) static void capture_route(void){
    __asm__ volatile("ldr r1, =0x10fbc5; ldrb r1, [r1]; sub r1,r1,#12; cmp r1,#5; bls plugin_capture; ldr r1,=0x10fbc5; ldr pc,=0x6e2e0");
}
__attribute__((naked)) static void preview_route(void){
    __asm__ volatile("ldr r1,=0x10fbc4; ldrb r1,[r1,#1]; sub r1,r1,#12; cmp r1,#5; bls plugin_preview; ldr r1,=0x10fbc4; ldr pc,=0x15ebc");
}
__attribute__((naked)) static void icon_route(void){
    __asm__ volatile("cmp r0,#12; ldrhs pc,=0x1dca4; add r0,r0,#0x5f; ldr pc,=0x1dd3c");
}
__attribute__((naked)) static void size_route(void){
    __asm__ volatile("ldr r0,=0x10fbc5; ldrb r0,[r0]; sub r0,r0,#12; cmp r0,#5; movls r0,#0x110000; lslhi r0,r1,#1; ldr r1,=state_storage; str r0,[r1,#56]; ldr pc,=0x6dfb8");
}
__attribute__((naked)) static void result_route(void){
    __asm__ volatile("str r0,[r6,#12]; push {r1,r2}; ldr r1,=state_storage; ldr r2,[r1,#48]; add r2,r2,#1; str r2,[r1,#48]; str r0,[r1,#60]; cmp r0,#0; ldreq r2,[r1,#52]; addeq r2,r2,#1; streq r2,[r1,#52]; beq 1f; ldr r1,=0x10fbc5; ldrb r1,[r1]; sub r1,r1,#12; cmp r1,#5; bhi 1f; add r2,r0,#0x110000; sub r2,r2,#16; ldr r1,=0xa5a5a5a5; str r1,[r2],#4; str r1,[r2],#4; str r1,[r2],#4; str r1,[r2]; 1: pop {r1,r2}; ldr pc,=0x6dfc4");
}
__attribute__((naked)) static void osd_route(void){
    __asm__ volatile("push {r0,lr}; ldr ip,=0x1442c; mov lr,pc; bx ip; push {r0-r3,ip,lr}; mrs r0,cpsr; push {r0,r1}; ldr r0,[sp,#32]; bl plugin_osd_label; pop {r0,r1}; msr cpsr_f,r0; pop {r0-r3,ip,lr}; add sp,sp,#8; ldr lr,=0x162e4; ldr pc,=0x162e4");
}
__attribute__((naked)) static void rgb_preview_route(void){
    __asm__ volatile("push {r0-r3,ip,lr}; mrs r2,cpsr; push {r2,r3}; ldr r1,=0x10fbc5; ldrb r1,[r1]; sub r1,r1,#12; cmp r1,#5; bhi 1f; mov r0,r5; bl plugin_preview_rgb565; pop {r2,r3}; msr cpsr_f,r2; pop {r0-r3,ip,lr}; ldr pc,=0x16120; 1: pop {r2,r3}; msr cpsr_f,r2; pop {r0-r3,ip,lr}; mov r0,r5; ldr pc,=0x160e8");
}
typedef struct {uint32_t address,expected,value;} Patch;
static const Patch patches[]={
    {0x1dc70,0x03a0000b,0x03a00011},{0x1dcfc,0xe350000b,0xe3500011},
    {0x6df94,0xe3500003,0xe3500009},{0x6e428,0xe3500003,0xe3500009},
    {0x160dc,0xe3500003,0xe3500009},
    {0x6e2dc,0xe51f1118,(uint32_t)(uintptr_t)capture_route},
    {0x15eb8,0xe51f12d4,(uint32_t)(uintptr_t)preview_route},
    {0x1dd38,0xe280005f,(uint32_t)(uintptr_t)icon_route},
    {0x6dfb4,0xe1a00081,(uint32_t)(uintptr_t)size_route},
    {0x6dfc0,0xe586000c,(uint32_t)(uintptr_t)result_route},
    {0x162e0,0xebfff851,(uint32_t)(uintptr_t)osd_route},
    {0x160e4,0xe1a00005,(uint32_t)(uintptr_t)rgb_preview_route}
};
__attribute__((section(".text.permanent_entry"))) uint32_t permanent_entry(void){
    uint32_t i;
    for(i=0;i<sizeof(patches)/sizeof(patches[0]);i++)
        if(*(volatile uint32_t *)(uintptr_t)patches[i].address!=patches[i].expected)return 0xe6;
    if(plugin_init()!=0x38)return 0xe1;
    for(i=0;i<sizeof(patches)/sizeof(patches[0]);i++){
        uint32_t value=patches[i].value,address=patches[i].address;
        if(i>=5)value=0xea000000|(((value-address-8)>>2)&0xffffff);
        *(volatile uint32_t *)(uintptr_t)address=value;
    }
    return 0x38;
}
#endif
