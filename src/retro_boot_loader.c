/* Fits the statically unreferenced worker at R2a2e0..R2a5b8. The byte-exact
 * firmware profile, payload checksum and relocations are fixed at build time.
 * Failure leaves all native filter routes untouched. No Flash writes. */
#include <stdint.h>
static volatile uint32_t installed __attribute__((section(".data.boot")))=0;
__attribute__((section(".text.boot_load"))) uint32_t boot_load(void){
    uint8_t *p;uint32_t i,sum=0;int result;
    if(installed)return 0x38;
    p=((void *(*)(uint32_t,uint32_t))0x51c)(PAYLOAD_BYTES,32);
    if(!p)return 0xe1;
    for(i=0;i<PAYLOAD_BYTES;i+=256){
        result=((int (*)(uint32_t,void *))0x119c)(PAYLOAD_FLASH+i,p+i);
        if(result)goto fail;
    }
    for(i=0;i<PAYLOAD_BYTES;i++)sum+=p[i];
    if(sum!=PAYLOAD_SUM)goto fail;
    for(i=0;i<RELOC_COUNT;i++){
        uint32_t off=*(uint32_t *)(p+RELOC_OFFSET+i*4);
        *(uint32_t *)(p+off)+=(uint32_t)(uintptr_t)p-PAYLOAD_LINK;
    }
    result=((uint32_t (*)(void))(uintptr_t)(p+ENTRY_OFFSET))();
    if(result!=0x38)goto fail;
    installed=(uint32_t)(uintptr_t)p;
    return 0x38;
fail:
    ((void (*)(void *))0x560)(p);return 0xe2;
}
__attribute__((naked,section(".text.boot_hook"))) void boot_hook(void){
    __asm__ volatile("push {r0-r3,ip,lr}; mrs r0,cpsr; push {r0,r1}; bl boot_load; pop {r0,r1}; msr cpsr_f,r0; pop {r0-r3,ip,lr}; push {r4-r11,lr}; ldr pc,=0x1d500");
}
