# Data table presentation

`IndustrialDataTable` keeps its native virtualized single-selection list and the
existing application-owned columns, cell templates, sorting and query state.

The default presentation uses a continuous table heading, 44-DIP minimum rows,
12-DIP text insets and one-DIP row/column separators. At column widths below
48 DIPs, horizontal insets reduce to 4 DIPs so the supported 24-DIP minimum still
has content space. The column resize target occupies the last 12 DIPs of each
heading without reserving a separate gap between headings.

Rows use `ListViewItemPresenter` for native selection, activation and keyboard
focus. Selected rows have a full-width theme-backed background and a straight
selection marker. Contrast themes use system highlight text on the selected
background. Column headings remain native buttons; fixed or invalid sort keys
have a readable label without an active sort marker.

The table surface fills the viewport when explicit columns are narrower than
the available space. Explicit application column widths are preserved; spare
space is not redistributed into the column model. Header/cell widths continue
to move together in one horizontal viewport.

A native vertical scrollbar is pinned to the visible table edge and mirrors
the list's native scrolling range. It stays available during horizontal
overflow. Its line increment is 44 DIPs and page increment follows the viewport.
Range, source changes, template replacement and unload release or reconcile
the corresponding listeners. Custom templates may omit the new optional
`PART_TableSurface`, `PART_HeaderSurface` and `PART_VerticalScroll` parts.

Loading, empty and error feedback sit outside the scrolling column extent,
so retry remains visible after horizontal scrolling. Filtering and pagination
slots remain outside the scrolling data region.

Regression coverage is in `tests/WinUI.DFUI.PackageSmoke/App.TableChecks.cs`: actual
package consumption verifies bounded realization of 10,000 rows, shared widths,
minimum-width padding, wide surfaces, horizontal alignment, pinned scrolling,
source shrink/replacement, visible retry, bindings, sorting, selection, theme
switching and custom template replacement.

This change does not alter the package version or promote the paused 2.0.0
commercial release work.
