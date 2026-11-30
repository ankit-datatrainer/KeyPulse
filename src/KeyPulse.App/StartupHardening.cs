using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using KeyPulse.Windows;

namespace KeyPulse.App;

internal static class StartupHardening
{
    /// <summary>
    /// Runs before any other code in KeyPulse.exe, so DLL search hardening is in place before
    /// WPF, audio or Win32 libraries are loaded.
    /// </summary>
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "Process-wide security setup must run before anything else.")]
    internal static void Initialize()
    {
        ProcessHardening.Apply();

        // NAudio's own [DllImport("winmm.dll")] calls can't carry our attribute; pin them here.
        ProcessHardening.PinImportsToSystem32(typeof(NAudio.Wave.WaveOutEvent).Assembly);
        ProcessHardening.PinImportsToSystem32(typeof(NAudio.Wave.WaveFormat).Assembly);
    }
}
