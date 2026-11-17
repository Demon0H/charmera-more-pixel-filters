/* Recovered non-permanent plugin layout from ram_retro_plugin.py.
 * build_ram.py prepends PLUGIN_LINK = <owned arena + 0x800>;.
 * State is external: -DPLUGIN_STATE=<owned arena + 0x80>.
 */
SECTIONS {
  . = PLUGIN_LINK;
  .text : {
    KEEP(*(.text.plugininit))
    KEEP(*(.text.plugin_capture))
    KEEP(*(.text.plugin_preview))
    KEEP(*(.text.plugin_release))
    KEEP(*(.text.plugin_benchmark))
    KEEP(*(.text.plugin_osd_label))
    *(.text*) *(.rodata*)
  }
  /DISCARD/ : { *(.ARM.exidx*) *(.ARM.extab*) *(.comment*) }
}
