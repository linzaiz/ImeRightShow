using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ImeRightShow
{
    internal sealed class IndicatorApplicationContext : ApplicationContext
    {
        private readonly AppSettings settings;
        private readonly IndicatorForm indicator;
        private readonly NotifyIcon notifyIcon;
        private readonly Timer pollTimer;
        private ImeStatus lastStatus;
        private bool paused;

        internal IndicatorApplicationContext()
        {
            settings = AppSettings.Load();
            lastStatus = ImeStatusDetector.GetCurrent();

            Screen initialScreen = ChooseInitialScreen();
            indicator = new IndicatorForm(settings);
            indicator.SetTargetScreen(initialScreen, false);
            indicator.SetStatus(lastStatus);
            indicator.Show();
            indicator.MoveToPreferredPosition();
            indicator.KeepAboveTaskbarIfNeeded();

            if (string.IsNullOrEmpty(settings.TargetScreenDevice))
            {
                settings.TargetScreenDevice = initialScreen.DeviceName;
                settings.Save();
            }

            notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "副屏输入法状态",
                Visible = true,
                ContextMenuStrip = BuildMenu()
            };
            notifyIcon.DoubleClick += delegate
            {
                indicator.Visible = true;
                indicator.MoveToPreferredPosition();
                indicator.KeepAboveTaskbarIfNeeded();
            };
            notifyIcon.ShowBalloonTip(
                2000,
                "ImeRightShow",
                "已在副屏任务栏附近显示输入法状态",
                ToolTipIcon.Info);

            pollTimer = new Timer { Interval = 100 };
            pollTimer.Tick += PollTimerTick;
            pollTimer.Start();

            SystemEvents.DisplaySettingsChanged += SystemEventsDisplaySettingsChanged;
        }

        private Screen ChooseInitialScreen()
        {
            Screen[] screens = Screen.AllScreens;
            if (!string.IsNullOrEmpty(settings.TargetScreenDevice))
            {
                Screen? saved = screens.FirstOrDefault(
                    screen => string.Equals(screen.DeviceName, settings.TargetScreenDevice, StringComparison.Ordinal));
                if (saved != null)
                {
                    return saved;
                }
            }

            return screens.FirstOrDefault(screen => !screen.Primary) ?? Screen.PrimaryScreen ?? screens[0];
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            var statusItem = new ToolStripMenuItem("状态：" + lastStatus.Description)
            {
                Enabled = false
            };
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());

            var displayMenu = new ToolStripMenuItem("显示到");
            Screen[] screens = Screen.AllScreens;
            for (int index = 0; index < screens.Length; index++)
            {
                Screen screen = screens[index];
                string name = "显示器 " + (index + 1) + (screen.Primary ? " (主屏)" : " (副屏)");
                var item = new ToolStripMenuItem(name)
                {
                    Checked = string.Equals(screen.DeviceName, settings.TargetScreenDevice, StringComparison.Ordinal)
                };
                item.Click += delegate
                {
                    indicator.SetTargetScreen(screen, true);
                    indicator.KeepAboveTaskbarIfNeeded();
                    notifyIcon.ContextMenuStrip = BuildMenu();
                };
                displayMenu.DropDownItems.Add(item);
            }
            menu.Items.Add(displayMenu);

            menu.Items.Add("重置到任务栏右下角", null, delegate
            {
                settings.CustomX = null;
                settings.CustomY = null;
                settings.Save();
                indicator.Visible = true;
                indicator.MoveToPreferredPosition();
                indicator.KeepAboveTaskbarIfNeeded();
            });

            var pauseItem = new ToolStripMenuItem("暂停显示")
            {
                Checked = paused
            };
            pauseItem.Click += delegate
            {
                paused = !paused;
                indicator.Visible = !paused;
                pauseItem.Checked = paused;
                if (!paused)
                {
                    indicator.KeepAboveTaskbarIfNeeded();
                }
            };
            menu.Items.Add(pauseItem);

            var startupItem = new ToolStripMenuItem("开机自动启动")
            {
                Checked = AppSettings.IsStartupEnabled()
            };
            startupItem.Click += delegate
            {
                bool enabled = !AppSettings.IsStartupEnabled();
                try
                {
                    AppSettings.SetStartupEnabled(enabled);
                }
                catch (Exception exception)
                {
                    MessageBox.Show(
                        "设置开机启动失败：" + exception.Message,
                        "ImeRightShow",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                startupItem.Checked = AppSettings.IsStartupEnabled();
            };
            menu.Items.Add(startupItem);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, delegate { ExitThread(); });
            return menu;
        }

        private void PollTimerTick(object? sender, EventArgs e)
        {
            if (!paused)
            {
                indicator.KeepAboveTaskbarIfNeeded();
            }

            ImeStatus current;
            try
            {
                current = ImeStatusDetector.GetCurrent();
            }
            catch
            {
                return;
            }

            if (current.HasSameDisplay(lastStatus))
            {
                return;
            }

            lastStatus = current;
            indicator.SetStatus(current);
            notifyIcon.Text = "输入法：" + current.Text + " - " + current.Description;
        }

        private void SystemEventsDisplaySettingsChanged(object? sender, EventArgs e)
        {
            if (indicator.IsDisposed)
            {
                return;
            }

            indicator.BeginInvoke(new Action(indicator.EnsureVisibleAfterDisplayChange));
            notifyIcon.ContextMenuStrip = BuildMenu();
        }

        protected override void ExitThreadCore()
        {
            SystemEvents.DisplaySettingsChanged -= SystemEventsDisplaySettingsChanged;
            pollTimer.Stop();
            pollTimer.Dispose();
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            indicator.Close();
            indicator.Dispose();
            base.ExitThreadCore();
        }
    }
}
