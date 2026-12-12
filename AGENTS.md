# AGENTS.md — Kestrel

Guidance for AI agents (and humans) working on this repository.

## Project Overview

Kestrel is a WPF desktop application (.NET 11, `net11.0-windows10.0.19041.0`) built with:

- **WPF** + **Windows Forms** interop (`UseWPF`, `UseWindowsForms`)
- **CommunityToolkit.Mvvm** for MVVM (source-generated observables and commands)
- **Microsoft.Extensions.DependencyInjection** for DI
- **Microsoft.Diagnostics.Tracing.TraceEvent** (ETW) for system metrics
- **WPF-UI.Tray** for tray integration

## Build & Test Executable Pattern

**There is exactly one canonical location for test executables: `artifacts/publish/`.**

Never save or copy built exes to ad-hoc paths. When generating a build for testing, always publish into the artifacts folder:

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o artifacts/publish
```

Rules:

- All test builds go to `artifacts/publish/` (gitignored). Do not create other output folders or copy exes elsewhere.
- Never commit anything under `bin/`, `obj/`, or `artifacts/`. These are build outputs, not source.
- If a stale exe exists outside `artifacts/publish/`, it should be deleted — duplicates cause testing against the wrong binary.
- Quick debug runs may use plain `dotnet build` / `dotnet run` (output lands in `bin/Debug/...`), but anything shared, saved, or handed off for testing belongs in `artifacts/publish/`.

## Code Quality Standards

- **Nullable reference types are enabled** (`<Nullable>enable</Nullable>`). Do not introduce nullable warnings; annotate correctly rather than suppressing.
- **ImplicitUsings is enabled.** Don't add redundant `using` directives for framework namespaces already covered.
- Follow existing MVVM structure: view models live in `ViewModels/`, views in `Views/`, platform/native code in `Interop/`, metrics providers in `Metrics/`, and shared services in `Services/`.
- Use CommunityToolkit.Mvvm source generators (`[ObservableProperty]`, `[RelayCommand]`) consistently with the existing view models rather than hand-rolling INotifyPropertyChanged.
- Keep Win32 P/Invoke declarations centralized in `Interop/` (e.g., `Win32Native.cs`) instead of scattering them across files.
- Dispose unmanaged resources and ETW traces properly; use `using`/`await using` patterns consistent with the codebase.

## Architecture Best Practices

- **MVVM discipline:** Views must not contain business logic. View models expose state and commands; views bind to them. Code-behind is limited to what WPF requires (lifecycle, input, interop glue).
- **Dependency injection:** Register services in the DI container (`App.xaml.cs`) and inject via constructors. Avoid static service locators or hidden global state.
- **Separation of concerns:** Metrics collection belongs in `Metrics/` providers behind interfaces; UI consumption belongs in view models. Do not couple ETW/diagnostic code to views.
- **Performance awareness:** Kestrel renders overlays/metrics at high frequency. Avoid allocations and blocking calls on the UI thread; batch updates and marshal to the dispatcher only when required.
- **Target framework stability:** The project targets `net11.0-windows10.0.19041.0`. Do not change the TFM or add platform-specific APIs outside what that SDK version supports without explicit discussion.

## Git Hygiene

- Never stage build outputs (`bin/`, `obj/`, `publish/`, `artifacts/`) — they are gitignored for a reason and were previously committed by mistake.
- Keep commits focused; update `README.md` when user-facing behavior changes.