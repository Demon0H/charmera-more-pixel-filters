/* Original worker RAM addresses, not SPI offsets; file offset = RAM + 0x200.
 * .data.boot (installed) follows text/rodata and is serialized as zero.
 * The complete image must fit [0x2a2e0, 0x2a5b8).
 */
SECTIONS {
  . = 172768;
  .text : {
    KEEP(*(.text.boot_hook))
    KEEP(*(.text.boot_load))
    *(.text*) *(.rodata*) *(.data*) *(.bss*)
  }
  /DISCARD/ : { *(.ARM.exidx*) *(.ARM.extab*) *(.comment*) }
}
