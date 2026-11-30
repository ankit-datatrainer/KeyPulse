using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace KeyPulse.Windows;

/// <summary>
/// Protects KeyPulse and its installer against DLL planting: when an .exe runs from a shared
/// folder such as Downloads, Windows would otherwise look for some system DLLs (winmm.dll for
/// audio, for example) next to the .exe first, so a malicious DLL saved there earlier would be
/// loaded into the process. These calls make Windows load system DLLs from System32 only.
/// </summary>
public static class ProcessHardening
{
    private const uint LOAD_LIBRARY_SEARCH_SYSTEM32 = 0x00000800;
    private const int ProcessImageLoadPolicy = 10;

    // PROCESS_MITIGATION_IMAGE_LOAD_POLICY bits: NoRemoteImages (1) | PreferSystem32Images (4).
    private const uint ImageLoadFlags = 0x1 | 0x4;

    private static int _applied;

    /// <summary>Call once, as early as possible in process start-up.</summary>
    public static void Apply()
    {
        if (Interlocked.Exchange(ref _applied, 1) != 0) return;

        try { SetDllDirectory(string.Empty); } catch { /* best effort */ }
        try { SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_SYSTEM32); } catch { /* best effort */ }
        try
        {
            var flags = ImageLoadFlags;
            SetProcessMitigationPolicy(ProcessImageLoadPolicy, ref flags, sizeof(uint));
        }
        catch
        {
            // Older Windows builds: the two calls above still apply.
        }
    }

    /// <summary>
    /// Makes the [DllImport]s of a third-party assembly (one we can't annotate ourselves) resolve
    /// system DLLs from System32 instead of the application folder.
    /// </summary>
    public static void PinImportsToSystem32(Assembly assembly)
    {
        try
        {
            NativeLibrary.SetDllImportResolver(assembly, ResolveFromSystem32);
        }
        catch (InvalidOperationException)
        {
            // A resolver is already registered for this assembly.
        }
    }

    private static IntPtr ResolveFromSystem32(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (string.IsNullOrEmpty(libraryName) || libraryName.IndexOfAny(['\\', '/', ':']) >= 0)
        {
            return IntPtr.Zero; // explicit paths keep the default behaviour
        }

        var fileName = libraryName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? libraryName : libraryName + ".dll";
        var systemPath = Path.Combine(Environment.SystemDirectory, fileName);
        return File.Exists(systemPath) && NativeLibrary.TryLoad(systemPath, out var handle) ? handle : IntPtr.Zero;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetDllDirectory(string lpPathName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetDefaultDllDirectories(uint directoryFlags);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessMitigationPolicy(int policy, ref uint buffer, int length);
}
