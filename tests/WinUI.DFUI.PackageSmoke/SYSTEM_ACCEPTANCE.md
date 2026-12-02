# Actual system presentation acceptance

Set `DFUI_SMOKE_SYSTEM_ACCEPTANCE=true` in the independently launched consumer
when an external owner changes actual Windows contrast/scale through Settings.
The consumer does not modify OS settings. Each selected launcher wraps its
existing content in a ThemeResource DfCanvas, the same application canvas used
by the Demo; no tested control template or binding is replaced by this wrapper.
The capability fixture waits for its child root to load before looking up the
window context on that canvas.

Existing binding/command/state/virtualization/template/layout checks remain.
The palette checkpoint observes restored default controls in both app theme
preferences: actual surface/ink roles, an instantiated matching Border and
native TextBlocks. Under real HC the roles must equal actual system Window and
WindowText, with readable contrast and matching rendered text. Notifications
also observe their native InfoBar template, and task labels must preserve the
same parsed execution Guid and derived status (native Guid display may contain
uppercase/braces). This is a bounded body-palette check, not every native glyph
or visual-state certification.

`system-palettes.json` records actual/expected colors, system colors, template
text samples, scale, native notification title/severity and task identity/state.
The PASS result adds `SystemObservation` with actual OS HC/scheme, XamlRoot scale,
root theme and PID. Ordinary runs leave these optional observations disabled.
HC mixed explicit Light/Dark InfoBars may legitimately use identical system
semantic colors; outside HC the independent Light/Dark expectation is retained.

The desktop owner must retain actual package/DLL identities, source/PDB proof,
normal consumer exits, and original-settings restoration receipts. A static
resource mapping or an environment variable alone is not actual HC/DPI proof.
