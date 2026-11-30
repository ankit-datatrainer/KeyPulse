using System.Threading;
using System.Windows;
using KeyPulse.App.Services;
using KeyPulse.App.Views;

namespace KeyPulse.App;

public partial class App : System.Windows.Application
{
    private const string MutexName = @"Local\KeyPulseProSingleInstanceMutex";
    private const string WakeEventName = @"Local\KeyPulseProWakeStudioEvent";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _wakeEvent;
    private AppController? _controller;
    private StudioWindow? _studioWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, MutexName, out var createdNew);
        if (!createdNew)
        {
            // Signal the running instance to open its Studio window
            try
            {
                using var existingWake = EventWaitHandle.OpenExisting(WakeEventName);
                existingWake.Set();
            }
            catch
            {
                // ignore
            }
            Shutdown();
            return;
        }

        _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName);
        StartWakeListener();

        _controller = new AppController(Dispatcher);
        _controller.OpenStudioRequested += ShowStudioWindow;
        _controller.Start();

        var startMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase))
                             || _controller.Settings.General.StartMinimizedToTray;

        if (!startMinimized)
        {
            ShowStudioWindow();
        }
    }

    private void StartWakeListener()
    {
        Task.Run(() =>
        {
            while (_wakeEvent is not null)
            {
                try
                {
                    if (_wakeEvent.WaitOne())
                    {
                        Dispatcher.BeginInvoke(ShowStudioWindow);
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    break;
                }
            }
        });
    }

    private void ShowStudioWindow()
    {
        if (_controller is null) return;

        if (_studioWindow is null)
        {
            _studioWindow = new StudioWindow(_controller);
            MainWindow = _studioWindow;
        }

        if (!_studioWindow.IsVisible)
        {
            _studioWindow.Show();
        }

        if (_studioWindow.WindowState == WindowState.Minimized)
        {
            _studioWindow.WindowState = WindowState.Normal;
        }

        _studioWindow.Activate();
        _studioWindow.Topmost = true;
        _studioWindow.Topmost = false;
        _studioWindow.Focus();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _studioWindow?.ForceExitClose();
        _controller?.Dispose();
        _wakeEvent?.Dispose();
        _wakeEvent = null;
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
