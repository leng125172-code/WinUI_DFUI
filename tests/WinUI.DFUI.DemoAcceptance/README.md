# Actual cached Demo routes

The Demo can compile a test-only observer with `-p:DfuiDemoAcceptance=true`.
Normal builds do not compile or call it. This is an acceptance fixture, not a
production API or navigation shortcut. CI checks that the opt-in consumer builds
against freshly packed packages in a separate artifacts directory.

Set `DFUI_DEMO_ACCEPTANCE_RESULTS` to an isolated output directory before launch.
The owning external desktop controller drives the real login, navigation and
Settings theme selector. A request file names the settled snapshot to record:

- `inputs-baseline`, `inputs-detached-dark`, `inputs-dark`,
  `inputs-detached-light`, `inputs-light`, `inputs-edit`, `inputs-model`.
- `feedback-baseline`, `feedback-detached-dark`, `feedback-dark`,
  `feedback-detached-light`, `feedback-light`.

Baseline input values are ST-03, quantity45, speed75, maintenance index1,
inspection/automatic enabled. `inputs-edit` observes a real UI edit to ST-04;
`inputs-model` changes that same ViewModel to ST-05 to verify the opposite binding
direction. Stable feedback Content state uses ST-09 retained and progress70;
no asynchronous reload is in flight when navigating away. Commit the native
TextBox edit by moving focus to the observed Content button before baseline;
its default two-way binding updates the source on loss of focus.

The observer reads the existing MainWindow Frame navigation service and captures
references to actual DI-singleton pages, models, controls, sources and commands.
It checks binding paths/modes and retained DataContexts without rebuilding views,
applying templates, registering new theme elements or setting theme preferences.
Settings snapshots require the original page to be unloaded and detached.
Returned-page snapshots record actual heading/summary and shell-canvas roles,
editor style inputs/native-host diagnostics, and four real InfoBar template
surfaces/title/message colors and contrast. Contrast composites actual visual
Border/Panel backgrounds up to the first opaque layer and respects native ink
alpha; transparent colors are not evidence of unreadable text. Internal native editing glyph colors
and disabled-state rendering are outside this fixture's certified scope.

Each response is written atomically as `<request>.json`; failures remain visible.
The controller must validate process identity and all assertions, close the owned
Demo normally, and match runtime framework DLLs to the intended frozen NuGets.
Use an isolated DfuiStorage__DataDirectory and disable Demo first-load failure.
Ordinary UIA values alone do not prove managed object or source identity.
