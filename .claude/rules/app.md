---
paths:
  - "src/App/**"
---

# Blazor

`EvilCase.App` is Blazor WebAssembly. A screen composes the `Ec` primitives from `Components/Ec`,
styled by the stylesheets in `wwwroot/css/` over the values in `wwwroot/css/ec-tokens.css`. SDD-020
rules the look.

- A style belongs in the stylesheet of its area and a value in `ec-tokens.css`; no class of a foreign
  library.
- Modal is native: `EcModal` over `dialog`. A date and a time go through `EcPicker`,
  a choice from a list through `EcSelect`.
- `Icons/AppIcons.cs` is the only icon source.
- A new page goes inside `MainLayout`, which authenticates it; outside it is an owner decision.

## Responsive

- Desktop is primary. A screen used daily is first-class on mobile, the rest must only not break.
- The breakpoint is `lg` (992 px), never mixed with `md`.
- Below `lg` a row of a data list reflows onto 2–3 lines and sorting is a select.
- Touch targets ≥ 44 px below `lg`. Form action buttons sticky at the bottom.
- The names of format and block-type changes in the version compare may stand in a tooltip alone.
- Unavoidable JS is TypeScript in `ts/` and goes through an
  `IJSObjectReference` disposed in `IAsyncDisposable`.
