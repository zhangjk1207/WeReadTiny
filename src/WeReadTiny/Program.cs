using System;
using System.Threading;
using System.Windows.Forms;

namespace WeReadTiny
{
    internal static class Program
    {
        private const string MutexName = "Local\\WeReadTiny.Application.30f6a6bd";
        private const string ActivationEventName = "Local\\WeReadTiny.Activate.30f6a6bd";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += OnThreadException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

                try
                {
                    LegacyDataMigration.MigrateIfNeeded();
                    using (EventWaitHandle activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName))
                    using (MainForm mainForm = new MainForm(new SettingsStore()))
                    using (ActivationListener listener = new ActivationListener(activationEvent, mainForm))
                    {
                        listener.Start();
                        Application.Run(mainForm);
                    }
                }
                catch (Exception exception)
                {
                    AppLog.Write(exception);
                    MessageBox.Show(
                        "应用启动失败。\r\n\r\n" + exception.Message,
                        "WeReadTiny",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs eventArgs)
        {
            ReportUnhandled(eventArgs.Exception);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs eventArgs)
        {
            ReportUnhandled(eventArgs.ExceptionObject as Exception);
        }

        private static void ReportUnhandled(Exception exception)
        {
            if (exception == null)
            {
                return;
            }

            AppLog.Write(exception);
            MessageBox.Show(
                "发生未处理的错误，程序会继续运行。\r\n\r\n" + exception.Message + "\r\n\r\n详细信息已写入 %LOCALAPPDATA%\\WeReadTiny\\error.log。",
                "WeReadTiny",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle activationEvent = EventWaitHandle.OpenExisting(ActivationEventName))
                {
                    activationEvent.Set();
                }
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // The first process is still starting and will show itself shortly.
            }
            catch (UnauthorizedAccessException)
            {
                // An existing instance from another security context owns the event.
            }
        }

        private sealed class ActivationListener : IDisposable
        {
            private readonly EventWaitHandle _activationEvent;
            private readonly MainForm _mainForm;
            private readonly Thread _thread;
            private volatile bool _stopped;

            internal ActivationListener(EventWaitHandle activationEvent, MainForm mainForm)
            {
                _activationEvent = activationEvent;
                _mainForm = mainForm;
                _thread = new Thread(Listen)
                {
                    IsBackground = true,
                    Name = "Single-instance activation listener"
                };
            }

            internal void Start()
            {
                _thread.Start();
            }

            public void Dispose()
            {
                _stopped = true;
                if (_thread.IsAlive)
                {
                    _thread.Join(1000);
                }
            }

            private void Listen()
            {
                while (!_stopped && !_mainForm.IsDisposed)
                {
                    try
                    {
                        if (!_activationEvent.WaitOne(250))
                        {
                            continue;
                        }

                        if (_stopped || _mainForm.IsDisposed || !_mainForm.IsHandleCreated)
                        {
                            continue;
                        }

                        _mainForm.BeginInvoke(new Action(_mainForm.ShowFromTray));
                    }
                    catch (ObjectDisposedException)
                    {
                        return;
                    }
                    catch (InvalidOperationException)
                    {
                        // The window handle is being recreated or torn down; keep listening.
                    }
                    catch (Exception exception)
                    {
                        AppLog.Write(exception);
                        return;
                    }
                }
            }
        }
    }
}
