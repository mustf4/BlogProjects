using System.Reflection;
using System.Runtime.InteropServices;

// Library code runs inside processes it does not control, so it must not change their DLL search settings.
// Instead, it resolves its own native dependency by full path, from the folder the library was installed to.
public static class ScannerNative
{
    public static void Register() => NativeLibrary.SetDllImportResolver(typeof(ScannerNative).Assembly, Resolve);

    private static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (name != "contoso.scanner")
            return IntPtr.Zero;   // everything else falls back to the default rules

        // Assembly.Location is empty in single-file applications.
        string folder = string.IsNullOrEmpty(assembly.Location)
            ? AppContext.BaseDirectory
            : Path.GetDirectoryName(assembly.Location)!;
        return NativeLibrary.Load(Path.Combine(folder, "native", "contoso.scanner.dll"));
    }

    [DllImport("contoso.scanner")]
    public static extern int scanner_version();
}
