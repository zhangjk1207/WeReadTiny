using System;
using System.Drawing;
using System.Windows.Forms;

namespace WeReadStealth
{
    internal interface ITrayHost
    {
        bool IsWindowVisible { get; }
        void ShowFromTray();
        void HideToTray();
        void ToggleTopMost();
        void ToggleToolbarAutoHide();
        void ToggleHotkeys();
        void ToggleTheme();
        void SetOpacityPercent(int percentage);
        void NavigateHome();
        void ExitApplication();
    }

    internal sealed class TrayIconController : IDisposable
    {
        private readonly ITrayHost _host;
        private readonly AppSettings _settings;
        private readonly ContextMenuStrip _menu;
        private readonly NotifyIcon _notifyIcon;

        internal TrayIconController(ITrayHost host, AppSettings settings, Icon icon)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _menu = new ContextMenuStrip();
            _menu.Opening += delegate { RebuildMenu(); };
            _notifyIcon = new NotifyIcon
            {
                Text = "WeReadTiny",
                Icon = icon ?? SystemIcons.Application,
                Visible = true,
                ContextMenuStrip = _menu
            };
            _notifyIcon.DoubleClick += delegate { _host.ShowFromTray(); };
        }

        internal void ShowBalloon(string title, string text, ToolTipIcon icon)
        {
            _notifyIcon.ShowBalloonTip(5000, title, text, icon);
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
        }

        private void RebuildMenu()
        {
            _menu.Items.Clear();
            _menu.Items.Add(_host.IsWindowVisible ? "隐藏" : "显示", null, delegate
            {
                if (_host.IsWindowVisible)
                {
                    _host.HideToTray();
                }
                else
                {
                    _host.ShowFromTray();
                }
            });
            _menu.Items.Add(new ToolStripMenuItem("置顶", null, delegate { _host.ToggleTopMost(); })
            {
                Checked = _settings.AlwaysOnTop
            });
            _menu.Items.Add(new ToolStripMenuItem("自动隐藏工具栏", null, delegate { _host.ToggleToolbarAutoHide(); })
            {
                Checked = _settings.AutoHideToolbar
            });
            _menu.Items.Add(new ToolStripMenuItem("启用全局快捷键", null, delegate { _host.ToggleHotkeys(); })
            {
                Checked = _settings.GlobalHotkeysEnabled
            });

            ToolStripMenuItem opacityMenu = new ToolStripMenuItem("透明度");
            foreach (int percentage in OpacityPolicy.Presets)
            {
                int selectedPercentage = percentage;
                opacityMenu.DropDownItems.Add(new ToolStripMenuItem(percentage + "%", null, delegate { _host.SetOpacityPercent(selectedPercentage); })
                {
                    Checked = (int)Math.Round(_settings.Opacity * 100) == percentage
                });
            }

            _menu.Items.Add(opacityMenu);
            _menu.Items.Add(_settings.Theme == "dark" ? "浅色主题" : "深色主题", null, delegate { _host.ToggleTheme(); });
            _menu.Items.Add("返回微信读书首页", null, delegate { _host.NavigateHome(); });
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("退出", null, delegate { _host.ExitApplication(); });
        }
    }
}
