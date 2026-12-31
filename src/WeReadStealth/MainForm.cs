using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WeReadStealth
{
    internal sealed class MainForm : Form, ITrayHost
    {
        private const int BaseControlBarHeight = 36;
        private const int BaseResizeBorderWidth = 6;
        private const int BaseScrollbarMaskWidth = 12;
        private const int BaseToolbarButtonWidth = 32;
        private const int BaseOpacityColumnWidth = 140;
        private const int BaseOpacityLabelWidth = 52;
        private const int BaseErrorPadding = 24;
        private const int BaseErrorButtonHeight = 36;

        private readonly SettingsStore _settingsStore;
        private readonly AppSettings _settings;
        private readonly WebViewHost _webViewHost;
        private readonly Panel _controlBar;
        private readonly TableLayoutPanel _toolbarLayout;
        private readonly Panel _scrollbarMask;
        private readonly Label _titleLabel;
        private readonly Button _themeButton;
        private readonly Button _pinButton;
        private readonly TableLayoutPanel _opacityPanel;
        private readonly TrackBar _opacitySlider;
        private readonly Label _opacityLabel;
        private readonly Button _hideButton;
        private readonly Button _closeButton;
        private readonly Panel _errorPanel;
        private readonly Label _errorLabel;
        private readonly Button _retryButton;
        private readonly TrayIconController _tray;
        private readonly Timer _saveTimer;
        private readonly Timer _toolbarTimer;
        private readonly ToolTip _toolTip;
        private readonly Font _titleFont;
        private readonly Font _smallFont;
        private readonly Font _errorFont;
        private readonly Font _symbolFont;
        private readonly Icon _applicationIcon;

        private HotkeyManager _hotkeyManager;
        private bool _hotkeyConflictsNotified;
        private bool _saveErrorNotified;
        private bool _exitRequested;
        private DateTime _lastToolbarInteractionUtc;

        internal MainForm(SettingsStore settingsStore)
        {
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
            _settings = _settingsStore.Load();

            Text = "WeReadTiny";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            TopMost = _settings.AlwaysOnTop;
            Opacity = _settings.Opacity;
            SetInitialBounds();

            _applicationIcon = LoadApplicationIcon();
            if (_applicationIcon != null)
            {
                Icon = _applicationIcon;
            }

            _toolTip = new ToolTip
            {
                AutomaticDelay = 350,
                AutoPopDelay = 6000,
                ShowAlways = true
            };

            _titleFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            _smallFont = new Font("Segoe UI", 8F);
            _errorFont = new Font("Microsoft YaHei UI", 10F);
            _symbolFont = new Font("Segoe UI Symbol", 11F);

            _webViewHost = new WebViewHost(ShowError, HideError, ApplyPageBackground);

            _controlBar = new Panel
            {
                Padding = new Padding(6, 2, 2, 2)
            };

            _scrollbarMask = new Panel
            {
                TabStop = false
            };

            _toolbarLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _toolbarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _toolbarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _titleLabel = new Label
            {
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Text = "微信读书",
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _titleFont,
                Margin = new Padding(4, 0, 2, 0)
            };

            _themeButton = CreateToolbarButton("◐", "切换主题 (Ctrl+Shift+M)", "切换浅色或深色工具栏主题");
            _pinButton = CreateToolbarButton("⌖", "置顶 (Ctrl+Shift+T)", "切换窗口置顶");
            _hideButton = CreateToolbarButton("−", "隐藏 (Ctrl+Shift+W)", "隐藏到系统托盘");
            _closeButton = CreateToolbarButton("×", "关闭到托盘 (Ctrl+Shift+B)", "关闭按钮会将窗口隐藏到系统托盘");

            _opacityPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            _opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _opacityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
            _opacityPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _opacitySlider = new TrackBar
            {
                Minimum = OpacityPolicy.MinimumPercent,
                Maximum = OpacityPolicy.MaximumPercent,
                TickStyle = TickStyle.None,
                SmallChange = 2,
                LargeChange = 10,
                TabStop = false,
                Value = OpacityPolicy.Clamp((int)Math.Round(_settings.Opacity * 100)),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 0, 0)
            };
            _opacityLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = _opacitySlider.Value + "%",
                Font = _smallFont,
                Margin = Padding.Empty
            };
            _opacityPanel.Controls.Add(_opacitySlider, 0, 0);
            _opacityPanel.Controls.Add(_opacityLabel, 1, 0);
            _toolTip.SetToolTip(_opacityPanel, "调整整个窗口透明度");
            _toolTip.SetToolTip(_opacitySlider, "调整整个窗口透明度");
            _toolTip.SetToolTip(_opacityLabel, "调整整个窗口透明度");

            _toolbarLayout.Controls.Add(_titleLabel, 0, 0);
            _toolbarLayout.Controls.Add(_themeButton, 1, 0);
            _toolbarLayout.Controls.Add(_pinButton, 2, 0);
            _toolbarLayout.Controls.Add(_opacityPanel, 3, 0);
            _toolbarLayout.Controls.Add(_hideButton, 4, 0);
            _toolbarLayout.Controls.Add(_closeButton, 5, 0);
            _controlBar.Controls.Add(_toolbarLayout);

            _errorPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false,
                Padding = new Padding(24)
            };
            _errorLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = _errorFont,
                AutoEllipsis = true
            };
            _retryButton = new Button
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                Text = "重试",
                FlatStyle = FlatStyle.Flat
            };
            _errorPanel.Controls.Add(_errorLabel);
            _errorPanel.Controls.Add(_retryButton);

            Controls.Add(_webViewHost.Control);
            Controls.Add(_scrollbarMask);
            Controls.Add(_errorPanel);
            Controls.Add(_controlBar);
            Controls.SetChildIndex(_controlBar, 0);
            Controls.SetChildIndex(_errorPanel, 1);
            Controls.SetChildIndex(_scrollbarMask, 2);
            Controls.SetChildIndex(_webViewHost.Control, 3);

            _tray = new TrayIconController(this, _settings, _applicationIcon);

            _saveTimer = new Timer { Interval = 400 };
            _saveTimer.Tick += SaveTimerOnTick;
            _toolbarTimer = new Timer { Interval = 100 };
            _toolbarTimer.Tick += ToolbarTimerOnTick;
            _lastToolbarInteractionUtc = DateTime.UtcNow;
            _toolbarTimer.Start();

            _themeButton.Click += delegate { ToggleTheme(); };
            _pinButton.Click += delegate { ToggleTopMost(); };
            _hideButton.Click += delegate { HideToTray(); };
            _closeButton.Click += delegate { HideToTray(); };
            _opacitySlider.ValueChanged += OpacitySliderOnValueChanged;
            _retryButton.Click += async delegate { await _webViewHost.InitializeOrReloadAsync(); };
            _titleLabel.MouseDown += DragWindow;
            _controlBar.MouseDown += DragWindow;

            LocationChanged += delegate { ScheduleSettingsSave(); };
            SizeChanged += delegate
            {
                UpdateLayoutBounds();
                ScheduleSettingsSave();
            };
            FormClosing += MainFormOnFormClosing;
            Shown += MainFormOnShown;

            ApplyTheme();
            UpdatePinState();
            ApplyMetrics();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.Style = WindowStyles.AddResizable(parameters.Style);
                return parameters;
            }
        }

        public bool IsWindowVisible
        {
            get { return Visible; }
        }

        public void ShowFromTray()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action(ShowFromTray));
                return;
            }

            Show();
            WindowState = FormWindowState.Normal;
            _lastToolbarInteractionUtc = DateTime.UtcNow;
            SetToolbarVisible(true);
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
        }

        public void HideToTray()
        {
            Hide();
        }

        public void ExitApplication()
        {
            SaveSettingsNow();
            _exitRequested = true;
            Close();
        }

        public void NavigateHome()
        {
            ShowFromTray();
            _ = _webViewHost.GoHomeAsync();
        }

        protected override void OnHandleCreated(EventArgs eventArgs)
        {
            base.OnHandleCreated(eventArgs);
            ApplyWindowFrameTheme();
            UpdateLayoutBounds();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs eventArgs)
        {
            base.OnDpiChanged(eventArgs);
            ApplyMetrics();
        }

        protected override void WndProc(ref Message message)
        {
            if (_hotkeyManager != null && _hotkeyManager.TryGetHotkey(message, out AppHotkey hotkey))
            {
                HandleHotkey(hotkey);
                return;
            }

            if (message.Msg == NativeMethods.WmNcHitTest)
            {
                base.WndProc(ref message);
                if (message.Result.ToInt32() == NativeMethods.HtClient)
                {
                    Point clientPoint = PointToClient(GetScreenPoint(message.LParam));
                    int hit = WindowResizePolicy.GetHit(clientPoint, ClientSize, ScalePx(BaseResizeBorderWidth));
                    if (hit != NativeMethods.HtClient)
                    {
                        message.Result = new IntPtr(hit);
                        return;
                    }
                }

                return;
            }

            base.WndProc(ref message);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _saveTimer.Dispose();
                _toolbarTimer.Dispose();
                _hotkeyManager?.Dispose();
                _tray.Dispose();
                _toolTip.Dispose();
                _webViewHost.Dispose();
                _titleFont.Dispose();
                _smallFont.Dispose();
                _errorFont.Dispose();
                _symbolFont.Dispose();
                _applicationIcon?.Dispose();
            }

            base.Dispose(disposing);
        }

        internal Control WebViewControl
        {
            get { return _webViewHost.Control; }
        }

        internal Control ToolbarControl
        {
            get { return _controlBar; }
        }

        internal Control ScrollbarMaskControl
        {
            get { return _scrollbarMask; }
        }

        internal Control ErrorPanelControl
        {
            get { return _errorPanel; }
        }

        internal bool IsToolbarVisible
        {
            get { return _controlBar.Visible; }
        }

        internal void SetToolbarVisible(bool visible)
        {
            if (_controlBar.Visible != visible)
            {
                _controlBar.Visible = visible;
            }
        }

        internal bool IsOpacitySliderFocused
        {
            get { return _opacitySlider.Focused; }
        }

        internal void FocusOpacitySlider()
        {
            _opacitySlider.Focus();
        }

        internal void EvaluateToolbar(Point screenCursor, DateTime utcNow)
        {
            Point clientCursor = PointToClient(screenCursor);
            bool cursorInside = clientCursor.X >= 0
                && clientCursor.Y >= 0
                && clientCursor.X < ClientSize.Width
                && clientCursor.Y < ClientSize.Height;
            int cursorY = cursorInside ? ToLogicalPixels(clientCursor.Y) : -1;
            bool cursorInteracting = cursorInside
                && (_controlBar.Visible
                    ? cursorY <= ToolbarVisibilityPolicy.InteractionHeight
                    : cursorY <= ToolbarVisibilityPolicy.RevealEdgeHeight);
            if (cursorInteracting)
            {
                _lastToolbarInteractionUtc = utcNow;
            }

            TimeSpan timeSinceInteraction = utcNow - _lastToolbarInteractionUtc;
            bool shouldShow = ToolbarVisibilityPolicy.ShouldShow(
                _settings.AutoHideToolbar,
                _controlBar.Visible,
                cursorInside,
                cursorY,
                timeSinceInteraction);
            SetToolbarVisible(shouldShow);
        }

        private async void MainFormOnShown(object sender, EventArgs eventArgs)
        {
            _lastToolbarInteractionUtc = DateTime.UtcNow;

            try
            {
                _hotkeyManager = new HotkeyManager(Handle);
                ApplyHotkeySettings();
                await _webViewHost.InitializeOrReloadAsync();
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
                ShowError("初始化失败：" + exception.Message);
            }
        }

        private void ApplyHotkeySettings()
        {
            if (_hotkeyManager == null)
            {
                return;
            }

            _hotkeyManager.UnregisterAll();
            if (!_settings.GlobalHotkeysEnabled)
            {
                return;
            }

            IReadOnlyList<AppHotkey> conflicts = _hotkeyManager.RegisterDefaults();
            if (conflicts.Count > 0 && !_hotkeyConflictsNotified)
            {
                _hotkeyConflictsNotified = true;
                string names = string.Join(", ", conflicts.Select(GetHotkeyText));
                _tray.ShowBalloon("部分快捷键不可用", names + " 已被其他程序占用。", ToolTipIcon.Warning);
            }
        }

        private void HandleHotkey(AppHotkey hotkey)
        {
            switch (hotkey)
            {
                case AppHotkey.ToggleVisibility:
                    if (Visible)
                    {
                        HideToTray();
                    }
                    else
                    {
                        ShowFromTray();
                    }

                    break;
                case AppHotkey.HideImmediately:
                    HideToTray();
                    break;
                case AppHotkey.ToggleTopMost:
                    ToggleTopMost();
                    break;
                case AppHotkey.CycleOpacity:
                    CycleOpacity();
                    break;
                case AppHotkey.ToggleTheme:
                    ToggleTheme();
                    break;
            }
        }

        public void ToggleTopMost()
        {
            _settings.AlwaysOnTop = !_settings.AlwaysOnTop;
            TopMost = _settings.AlwaysOnTop;
            UpdatePinState();
            ScheduleSettingsSave();
        }

        public void ToggleTheme()
        {
            _settings.Theme = _settings.Theme == "dark" ? "light" : "dark";
            ApplyTheme();
            UpdatePinState();
            ScheduleSettingsSave();
        }

        public void ToggleToolbarAutoHide()
        {
            _settings.AutoHideToolbar = !_settings.AutoHideToolbar;
            _lastToolbarInteractionUtc = DateTime.UtcNow;
            SetToolbarVisible(true);
            ScheduleSettingsSave();
        }

        public void ToggleHotkeys()
        {
            _settings.GlobalHotkeysEnabled = !_settings.GlobalHotkeysEnabled;
            ApplyHotkeySettings();
            ScheduleSettingsSave();
        }

        public void SetOpacityPercent(int percentage)
        {
            _opacitySlider.Value = OpacityPolicy.Clamp(percentage);
        }

        private void CycleOpacity()
        {
            SetOpacityPercent(OpacityPolicy.Next(_opacitySlider.Value));
        }

        private void OpacitySliderOnValueChanged(object sender, EventArgs eventArgs)
        {
            _settings.Opacity = _opacitySlider.Value / 100.0;
            Opacity = _settings.Opacity;
            _opacityLabel.Text = _opacitySlider.Value + "%";
            ScheduleSettingsSave();
        }

        private void ToolbarTimerOnTick(object sender, EventArgs eventArgs)
        {
            if (!Visible || WindowState == FormWindowState.Minimized)
            {
                return;
            }

            EvaluateToolbar(Cursor.Position, DateTime.UtcNow);
        }

        private void UpdateLayoutBounds()
        {
            _controlBar.Bounds = new Rectangle(0, 0, ClientSize.Width, ScalePx(BaseControlBarHeight));
            int maskWidth = ScalePx(BaseScrollbarMaskWidth);
            _scrollbarMask.Bounds = new Rectangle(
                Math.Max(0, ClientSize.Width - maskWidth),
                0,
                maskWidth,
                ClientSize.Height);
        }

        private void ApplyMetrics()
        {
            int buttonWidth = ScalePx(BaseToolbarButtonWidth);
            _toolbarLayout.ColumnStyles[1].Width = buttonWidth;
            _toolbarLayout.ColumnStyles[2].Width = buttonWidth;
            _toolbarLayout.ColumnStyles[3].Width = ScalePx(BaseOpacityColumnWidth);
            _toolbarLayout.ColumnStyles[4].Width = buttonWidth;
            _toolbarLayout.ColumnStyles[5].Width = buttonWidth;
            _opacityPanel.ColumnStyles[1].Width = ScalePx(BaseOpacityLabelWidth);
            _errorPanel.Padding = new Padding(ScalePx(BaseErrorPadding));
            _retryButton.Height = ScalePx(BaseErrorButtonHeight);
            MinimumSize = new Size(ScalePx(AppSettings.MinimumWidth), ScalePx(AppSettings.MinimumHeight));
            UpdateLayoutBounds();
        }

        private void ApplyTheme()
        {
            UiTheme theme = CurrentTheme;
            _controlBar.BackColor = theme.Background;
            _controlBar.ForeColor = theme.Foreground;
            _titleLabel.ForeColor = theme.Foreground;
            _opacityLabel.ForeColor = theme.Foreground;
            _errorPanel.BackColor = theme.Background;
            _errorPanel.ForeColor = theme.Foreground;
            _errorLabel.ForeColor = theme.Foreground;

            foreach (Button button in new[] { _themeButton, _pinButton, _hideButton, _closeButton, _retryButton })
            {
                button.BackColor = theme.Background;
                button.ForeColor = theme.Foreground;
                button.FlatAppearance.BorderColor = theme.Border;
                button.FlatAppearance.MouseOverBackColor = theme.Border;
            }

            _closeButton.ForeColor = theme.Danger;
            _retryButton.ForeColor = theme.Accent;
            BackColor = theme.Border;
            _webViewHost.Control.DefaultBackgroundColor = theme.Background;
            ApplyWindowFrameTheme();
        }

        private void ApplyWindowFrameTheme()
        {
            if (!IsHandleCreated)
            {
                return;
            }

            int darkMode = _settings.Theme == "dark" ? 1 : 0;
            NativeMethods.DwmSetWindowAttribute(
                Handle,
                NativeMethods.DwmwaUseImmersiveDarkMode,
                ref darkMode,
                sizeof(int));

            int borderColor = NativeMethods.DwmColorNone;
            NativeMethods.DwmSetWindowAttribute(
                Handle,
                NativeMethods.DwmwaBorderColor,
                ref borderColor,
                sizeof(int));
        }

        private void UpdatePinState()
        {
            UiTheme theme = CurrentTheme;
            _pinButton.Text = _settings.AlwaysOnTop ? "●" : "○";
            _pinButton.ForeColor = _settings.AlwaysOnTop ? theme.Accent : theme.Foreground;
            _toolTip.SetToolTip(_pinButton, _settings.AlwaysOnTop ? "已置顶，点击取消 (Ctrl+Shift+T)" : "点击置顶 (Ctrl+Shift+T)");
        }

        private UiTheme CurrentTheme
        {
            get { return _settings.Theme == "dark" ? UiTheme.Dark : UiTheme.Light; }
        }

        private void MainFormOnFormClosing(object sender, FormClosingEventArgs eventArgs)
        {
            if (!_exitRequested && eventArgs.CloseReason == CloseReason.UserClosing)
            {
                eventArgs.Cancel = true;
                HideToTray();
                return;
            }

            SaveSettingsNow();
        }

        private void ScheduleSettingsSave()
        {
            if (_exitRequested || WindowState == FormWindowState.Minimized)
            {
                return;
            }

            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void SaveTimerOnTick(object sender, EventArgs eventArgs)
        {
            _saveTimer.Stop();
            SaveSettingsNow();
        }

        private void SaveSettingsNow()
        {
            if (WindowState == FormWindowState.Normal)
            {
                _settings.X = Bounds.X;
                _settings.Y = Bounds.Y;
                _settings.Width = Bounds.Width;
                _settings.Height = Bounds.Height;
            }

            try
            {
                _settingsStore.Save(_settings);
            }
            catch (Exception exception)
            {
                AppLog.Write(exception);
                if (!_saveErrorNotified)
                {
                    _saveErrorNotified = true;
                    _tray.ShowBalloon("设置保存失败", "无法写入设置文件：" + exception.Message, ToolTipIcon.Warning);
                }
            }
        }

        private void SetInitialBounds()
        {
            Rectangle bounds = new Rectangle(
                _settings.X ?? 100,
                _settings.Y ?? 100,
                _settings.Width,
                _settings.Height);

            bool intersectsScreen = Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds));
            if (_settings.X.HasValue && _settings.Y.HasValue && intersectsScreen)
            {
                Bounds = bounds;
            }
            else
            {
                Size = new Size(_settings.Width, _settings.Height);
                StartPosition = FormStartPosition.CenterScreen;
            }
        }

        private Button CreateToolbarButton(string text, string accessibleName, string tooltip)
        {
            Button button = new Button
            {
                Dock = DockStyle.Fill,
                Text = text,
                AccessibleName = accessibleName,
                TabStop = false,
                FlatStyle = FlatStyle.Flat,
                Margin = Padding.Empty,
                Font = _symbolFont,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            _toolTip.SetToolTip(button, tooltip);
            return button;
        }

        private void DragWindow(object sender, MouseEventArgs eventArgs)
        {
            if (eventArgs.Button != MouseButtons.Left)
            {
                return;
            }

            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WmNcLButtonDown, new IntPtr(NativeMethods.HtCaption), IntPtr.Zero);
        }

        private int ScalePx(int pixels)
        {
            return (int)Math.Round(pixels * (DeviceDpi / 96.0));
        }

        private int ToLogicalPixels(int pixels)
        {
            return (int)Math.Floor(pixels * 96.0 / DeviceDpi);
        }

        private void ShowError(string message)
        {
            if (IsDisposed)
            {
                return;
            }

            _errorLabel.Text = message;
            _errorPanel.Visible = true;
        }

        private void HideError()
        {
            if (IsDisposed)
            {
                return;
            }

            _errorPanel.Visible = false;
        }

        private void ApplyPageBackground(Color color)
        {
            if (IsDisposed)
            {
                return;
            }

            _scrollbarMask.BackColor = color;
        }

        private static Point GetScreenPoint(IntPtr lParam)
        {
            long value = lParam.ToInt64();
            int x = unchecked((short)(value & 0xffff));
            int y = unchecked((short)((value >> 16) & 0xffff));
            return new Point(x, y);
        }

        private static Icon LoadApplicationIcon()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "icon.ico");
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return new Icon(path);
            }
            catch (IOException exception)
            {
                AppLog.Write(exception);
                return null;
            }
            catch (ArgumentException exception)
            {
                AppLog.Write(exception);
                return null;
            }
        }

        private static string GetHotkeyText(AppHotkey hotkey)
        {
            switch (hotkey)
            {
                case AppHotkey.ToggleVisibility: return "Ctrl+Shift+W";
                case AppHotkey.HideImmediately: return "Ctrl+Shift+B";
                case AppHotkey.ToggleTopMost: return "Ctrl+Shift+T";
                case AppHotkey.CycleOpacity: return "Ctrl+Shift+O";
                case AppHotkey.ToggleTheme: return "Ctrl+Shift+M";
                default: return hotkey.ToString();
            }
        }
    }
}
