# The DLL That Wasn't Supposed to Load: Understanding DLL Search Order Hijacking on Windows

Code for [The DLL That Wasn't Supposed to Load: Understanding DLL Search Order Hijacking on Windows](https://bytesavant.net/articles/unintended-dll-loading-windows), published May 14, 2026.

Loader restrictions for an application, safe native loading for a library, and a module inventory.

| File | What it is |
|---|---|
| `LoaderDemo/ImageLoadPolicy.cs` | Process-wide loader restrictions, applied as early as possible at startup. |
| `LoaderDemo/ScannerNative.cs` | How a library loads its own native dependency by full path, without changing the host process's DLL search settings. |
| `LoaderDemo/ModuleInventory.cs` | Lists every loaded module and flags those that come from an unexpected folder. |
| `LoaderDemo/Program.cs` | Applies the policy, loads SQLite's native library, and prints the inventory. |

## Run

```bash
dotnet run --project LoaderDemo
```

Windows only.
