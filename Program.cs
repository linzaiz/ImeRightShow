using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ImeRightShow
{
    internal static class Program
    {
        private const string InstanceMutexName = "ImeRightShow_SingleInstance";

        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ImeRightShow",
            "startup.log");

        [STAThread]
        private static void Main(string[] args)
        {
            Log("---- start, PID=" + Environment.ProcessId + " ----");

            try
            {
                if (args.Length > 0 && string.Equals(args[0], "--probe", StringComparison.OrdinalIgnoreCase))
                {
                    NativeMethods.AttachConsole(-1);
                    for (int index = 0; index < 30; index++)
                    {
                        Console.WriteLine(ImeStatusDetector.GetCurrent().ToString());
                        Thread.Sleep(500);
                    }
                    return;
                }

                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (sender, eventArgs) =>
                {
                    Log("UI exception: " + eventArgs.Exception);
                    ShowError(eventArgs.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += (sender, eventArgs) =>
                {
                    Log("Unhandled exception: " + eventArgs.ExceptionObject);
                };

                using var mutex = new Mutex(false, InstanceMutexName);
                bool ownsInstance = false;
                try
                {
                    ownsInstance = mutex.WaitOne(0, false);
                }
                catch (AbandonedMutexException)
                {
                    // The previous process was killed. Windows transfers ownership to us.
                    ownsInstance = true;
                    Log("Recovered the instance lock from a killed process.");
                }

                if (!ownsInstance)
                {
                    Log("Another instance is already running.");
                    MessageBox.Show(
                        "ImeRightShow 已经在运行。\n请查看副屏任务栏附近或右下角托盘图标。",
                        "ImeRightShow",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                NativeMethods.EnablePerMonitorDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new IndicatorApplicationContext());
                Log("Application message loop ended.");

                try
                {
                    if (ownsInstance)
                    {
                        mutex.ReleaseMutex();
                    }
                }
                catch (ApplicationException)
                {
                    // The mutex was already released while shutting down.
                }
            }
            catch (Exception exception)
            {
                Log("Fatal startup error: " + exception);
                ShowError(exception);
            }

            Log("---- exit ----");
        }

        private static void ShowError(Exception exception)
        {
            MessageBox.Show(
                "ImeRightShow 遇到错误：\n" + exception.Message + "\n\n日志：" + LogPath,
                "ImeRightShow",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void Log(string message)
        {
            try
            {
                string? directory = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllText(
                    LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine);
            }
            catch
            {
                // Logging must never prevent the indicator from running.
            }
        }
    }
}
