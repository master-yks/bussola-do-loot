using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ChestCounter.Gui;

public partial class App : Application
{
    private Mutex? _instanceMutex;
    private EventWaitHandle? _showWindowEvent;
    private CancellationTokenSource? _wakeupCts;
    private bool _ownsMutex;
    private long _lastDispatcherExceptionTick;
    private int _rapidExceptionCount;

    protected override void OnStartup(StartupEventArgs e)
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Global resilience hooks so transient OS/GDI/WinRT exceptions never terminate the app silently,
        // while still preventing infinite dispatcher exception loops.
        DispatcherUnhandledException += (_, args) =>
        {
            LogCrash("DispatcherUnhandledException", args.Exception);
            long now = Environment.TickCount64;
            if (now - _lastDispatcherExceptionTick < 5000) _rapidExceptionCount++;
            else _rapidExceptionCount = 1;
            _lastDispatcherExceptionTick = now;
            args.Handled = _rapidExceptionCount <= 10;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex) LogCrash("AppDomainUnhandledException", ex);
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogCrash("UnobservedTaskException", args.Exception);
            args.SetObserved();
        };

        // Optional automated visual verification mode: renders workspace tabs & responsive states to PNG and exits cleanly.
        int verifyIdx = Array.FindIndex(e.Args, a => a.Equals("--verify-ui", StringComparison.OrdinalIgnoreCase));
        bool isVerifyMode = verifyIdx >= 0 && verifyIdx + 1 < e.Args.Length;

        if (!isVerifyMode)
        {
            // Single-instance check: if already running (e.g. minimized to tray), wake the existing window!
            _instanceMutex = new Mutex(true, $@"Local\{AppChannel.Name}GuiSingleInstance", out bool createdNew);
            _ownsMutex = createdNew;
            _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{AppChannel.Name}GuiWakeup");

            if (!createdNew)
            {
                try { _showWindowEvent.Set(); } catch { }
                try { _showWindowEvent.Dispose(); } catch { }
                try { _instanceMutex.Dispose(); } catch { }
                _showWindowEvent = null;
                _instanceMutex = null;
                Shutdown(0);
                return;
            }
        }

        base.OnStartup(e);

        var main = new MainWindow(isVerifyMode);
        MainWindow = main;
        main.Show();

        if (isVerifyMode)
        {
            string outDir = e.Args[verifyIdx + 1];
            main.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, async () =>
            {
                await Task.Delay(900);
                try
                {
                    main.ExportWorkspaceSnapshots(outDir);
                    Shutdown(0);
                }
                catch (Exception ex)
                {
                    LogCrash("ExportWorkspaceSnapshots", ex);
                    Shutdown(1);
                }
            });
            return;
        }

        _wakeupCts = new CancellationTokenSource();
        var token = _wakeupCts.Token;
        var waitHandle = _showWindowEvent!;
        Task.Run(() =>
        {
            WaitHandle[] handles = [waitHandle, token.WaitHandle];
            while (!token.IsCancellationRequested)
            {
                int idx = WaitHandle.WaitAny(handles);
                if (idx != 0 || token.IsCancellationRequested) break;
                Dispatcher.BeginInvoke(() => main.BringToFront());
            }
        }, token);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _wakeupCts?.Cancel(); } catch { }
        try { _wakeupCts?.Dispose(); } catch { }
        try { _showWindowEvent?.Dispose(); } catch { }
        try
        {
            if (_ownsMutex) _instanceMutex?.ReleaseMutex();
            _instanceMutex?.Dispose();
        }
        catch { }
        base.OnExit(e);
    }

    private static void LogCrash(string kind, Exception ex)
    {
        try
        {
            var dir = AppChannel.DataDirectory;
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "diagnostics.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {kind}: {ex}\r\n\r\n");
        }
        catch { }
    }
}
