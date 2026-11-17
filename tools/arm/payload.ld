/* Recovered from the original build_permanent.py. Order affects the binary.
 * .text.plugininit is included by .text*; .data.state by .data*.
 * Keep BSS serialized in the one PROGBITS output section.
 * The relocation-check link changes only ". = 65536;" to ". = 1114112;".
 */
SECTIONS {
  . = 65536;
  .text : {
    KEEP(*(.text.permanent_entry))
    KEEP(*(.text.plugin_release))
    KEEP(*(.text.plugin_benchmark))
    *(.text*) *(.rodata*) *(.data*) *(.bss*)
  }
  /DISCARD/ : { *(.ARM.exidx*) *(.ARM.extab*) *(.comment*) }
}
