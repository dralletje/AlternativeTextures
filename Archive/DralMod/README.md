# DralMod (archived)

[`DralMod.cs`](DralMod.cs) was the small framework the mod's parts were built on, in `AlternativeTextures/MetaFramework/` until the mod was split into projects. It isn't compiled anymore: nothing in `Archive/` is part of a project. It's kept because some of its ideas may be worth reusing.

## What it does

A SMAPI mod is one `Mod` class. DralMod lets it consist of **sub-mods**, each with its own `Entry()`, built as a tree:

- Every sub-mod gets a `DralModContext<TParent, TMe>`: the SMAPI `Helper`, `Monitor` and `ModManifest`, plus a typed `Parent`.
- A parent creates its children with `context.Scoped(context => new Child(context))`. The child's context has the parent as its `Parent`.
- A parent offers things to its children by implementing `HasMod<T>` (`T GetMod()`). A child states what it needs as a generic constraint, for example `class ContentPackLoaderMod<TParent> where TParent : HasMod<TextureManager>`. It then gets it with `context.Parent.GetMod<TextureManager>()`.
- `Parent` and the context's own instance are resolved lazily (`GetParent` / `GetMe`). So children can be created in the parent's field initializers, before the parent itself is done constructing.
- `Entry()` returns an `IDisposable?`, meant for undoing what the sub-mod set up.

The `where TParent : HasMod<T>` constraint is the interesting part: **dependency injection that the compiler checks**, without a container. Adding a sub-mod to a parent that doesn't provide what it needs is a compile error at the line that creates it, not a runtime failure.

## Why it's no longer needed here

- When the mod was split into the Core, Rendering and Tools projects, the compiler took over the job of keeping the parts apart. Rendering and Tools can only use Core, and never each other.
- What was left of the `HasMod` lookups were two: the content pack loader getting the `TextureManager`, which is also a global, and the menus getting the custom tool registry. Two constructor arguments do that more plainly than generic parent types on every sub-mod.
- Nothing ever used the `IDisposable` that `Entry()` returns.

So the sub-mods are now plain classes. `ModEntry` creates them with what they need: `new App(helper, monitor, manifest, customToolMod)`.

## What might be worth reusing

- **Compile-time-checked requirements** (`where TParent : HasMod<T>`), for a mod with many sub-mods that share services. There, passing everything through constructors gets unwieldy.
- **Undoable `Entry()`**: if a mod should ever be able to switch parts on and off at runtime, or reload them while developing, each part returning one `IDisposable` that unhooks its events and Harmony patches is a neat shape for that.
