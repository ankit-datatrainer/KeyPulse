using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using KeyPulse.Windows;

namespace KeyPulse.Installer;

internal static class StartupHardening
{
    /// <summary>
    /// Setup programs are usually run straight from the Downloads folder, the classic place for
    /// a planted DLL. Load system DLLs from System32 only, before anything else runs.
    /// </summary>
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "Process-wide security setup must run before anything else.")]
    internal static void Initialize() => ProcessHardening.Apply();
}
