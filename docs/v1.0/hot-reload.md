# Hot Reload Notes

## External assemblies and Node types

Godot C# hot-reload unloads the **game** assembly. Types that subclass `Node` / `GodotObject` inside a referenced NuGet DLL often cause `ScriptTypeBiMap` duplicate-key errors and failed unload ([Godot #75352](https://github.com/godotengine/godot/issues/75352) and related).

This library avoids shipping such types. Hosts, inject stubs, and AutoNode stubs are **source-generated into your project**.

## Practical tips

- After changing `ConfigureServices` registrations, **restart** the game/editor so hosts rebuild
- If you see `Failed to unload assemblies` / duplicate key errors, fully quit the editor, optionally delete `.godot/mono`, reopen, and rebuild
- Prefer editing C# while stopped, then Build → Run

## Further Reading

> **How it works:** [Architecture — Design goals](architecture.md#design-goals)
