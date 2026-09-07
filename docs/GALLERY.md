# Zidimi UI Gallery

The Gallery is split conceptually into two layers:

- **Components** — neutral control reference pages. These demonstrate API surface, variants, visual states, interaction behavior, lifecycle expectations and edge cases.
- **Templates** — optional application compositions showing how controls can be combined into a real screen. Templates are not used as the canonical definition of a control.

## Standard example layout

Every new component showcase should follow this order:

1. Overview and intended use
2. Interactive preview
3. Variants and states
4. Boundary/edge-case example
5. Public properties and events
6. Animation/transition behavior
7. Copyable XAML/C# example
8. Accessibility and keyboard behavior when applicable

## Code overlay

`GalleryCodeExample` is the shared preview/code surface. A component example provides its code once and automatically gets:

- preview surface
- show/hide code action
- copy-to-clipboard action
- language label
- consistent styling

This keeps code presentation independent from the component implementation and avoids duplicating overlay markup throughout every Gallery page.

## API inventory

`ControlApiCatalog` reflects over the shipped `Zidimi.UI.Wpf` assembly and lists public dependency properties and template parts. This intentionally verifies the public surface rather than relying on a manually maintained list.

## Neutrality rule

Component pages must not require a Zidimi product domain to understand the control. Examples should use generic concepts such as names, files, values, states, messages and sample data. Product-specific dashboards belong under Templates.
