// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Win32;
using Path = System.IO.Path;
using StrokePath = System.Windows.Shapes.Path;
using Forms = System.Windows.Forms;
using Grid = System.Windows.Controls.Grid;
using Calendar = System.Windows.Controls.Calendar;

namespace Rixu
{
    public partial class Main : Window
    {
        Data data;
        int page = 0;
        Grid root, host, shade;
        TextBlock toastText, miniClock;
        Border toastBox;
        Action overlayClose;
        Func<bool> dirty;
        DispatcherTimer toastTimer, tick;
        DateTime today = DateTime.Today;
        bool testing, booted, quitting, hotActive;
        Forms.NotifyIcon tray;
        HwndSource source;
        const int HotId = 4431;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        string exePath
        {
            get
            {
                return System.Reflection.Assembly.GetExecutingAssembly().Location;
            }
        }

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr handle, int id, uint mods, uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr handle, int id);
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int field, ref int value, int size);
        public Main(Data initial, bool verify = false)
        {
            testing = verify;
            data = initial;
            Title = "日序";
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
            FontSize = 14;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            Language = System.Windows.Markup.XmlLanguage.GetLanguage("zh-CN");
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Rect area = SystemParameters.WorkArea;
            Width = Math.Min(1250, area.Width * .91);
            Height = Math.Min(810, area.Height * .91);
            MinWidth = Math.Min(920, area.Width);
            MinHeight = Math.Min(580, area.Height);
            root = new Grid();
            Content = root;
            toastTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3.8)
            };
            toastTimer.Tick += delegate
            {
                toastTimer.Stop();
                toastBox.Visibility = Visibility.Collapsed;
            };
            tick = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            tick.Tick += delegate
            {
                Pulse();
            };
            PreviewKeyDown += OnKey;
            Build();
            if (testing)
                return;
            SourceInitialized += delegate
            {
                source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                source.AddHook(Wnd);
                SetTitleColor();
                tray = new Forms.NotifyIcon
                {
                    Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath),
                    Text = "日序",
                    Visible = true
                };
                tray.DoubleClick += delegate
                {
                    Reveal();
                };
                tray.BalloonTipClicked += delegate
                {
                    Reveal();
                };
                var menu = new Forms.ContextMenuStrip();
                menu.Items.Add("打开日序", null, delegate
                {
                    Reveal();
                });
                menu.Items.Add("快速记录", null, delegate
                {
                    QuickOpen();
                });
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add("退出", null, delegate
                {
                    quitting = true;
                    Close();
                });
                tray.ContextMenuStrip = menu;
                Keys();
                booted = true;
                tick.Start();
            };
            Loaded += delegate
            {
                Pulse();
            };
            Closing += (s, e) =>
            {
                if (!quitting && data.Tray)
                {
                    Hide();
                    e.Cancel = true;
                    return;
                }

                if (!CanLeave())
                {
                    e.Cancel = true;
                    quitting = false;
                    return;
                }

                if (data.Timer.Running && data.Timer.Mode == 1)
                    data.Timer.Pause(DateTime.UtcNow);
                if (!Save() && !Ask("尚未保存成功。确定要退出吗？"))
                {
                    e.Cancel = true;
                    quitting = false;
                    return;
                }

                tick.Stop();
                toastTimer.Stop();
                if (hotActive)
                    UnregisterHotKey(source.Handle, HotId);
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }
            };
            Application.Current.SessionEnding += delegate
            {
                quitting = true;
            };
            SystemEvents.UserPreferenceChanged += Prefs;
            Closed += delegate
            {
                SystemEvents.UserPreferenceChanged -= Prefs;
            };
        }

        void Prefs(object sender, UserPreferenceChangedEventArgs args)
        {
            if (data.Theme == 0)
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (shade.Visibility != Visibility.Visible && IsLoaded)
                        Build();
                }));
        }

        void SetTitleColor()
        {
            if (source != null)
            {
                int dark = night ? 1 : 0;
                try
                {
                    DwmSetWindowAttribute(source.Handle, 20, ref dark, 4);
                }
                catch
                {
                }
            }
        }

        void Keys()
        {
            if (source == null)
                return;
            if (hotActive)
            {
                UnregisterHotKey(source.Handle, HotId);
                hotActive = false;
            }

            if (data.Hotkey)
            {
                hotActive = RegisterHotKey(source.Handle, HotId, 0x4003, 78);
                if (!hotActive)
                    Toast("全局快捷键已被占用，仍可在窗口内按 Ctrl + N");
            }
        }

        IntPtr Wnd(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x312 && w.ToInt32() == HotId)
            {
                handled = true;
                Dispatcher.BeginInvoke(new Action(QuickOpen));
            }

            return IntPtr.Zero;
        }

        public void Reveal()
        {
            if (!IsVisible)
                Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
        }

        public void QuickOpen()
        {
            Reveal();
            if (shade.Visibility != Visibility.Visible)
                EditEntry(null, 0, DateTime.Today);
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && shade.Visibility == Visibility.Visible)
            {
                e.Handled = true;
                Dismiss();
                return;
            }

            if (shade.Visibility == Visibility.Visible)
                return;
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.N)
                {
                    e.Handled = true;
                    QuickOpen();
                }

                if (e.Key == Key.F)
                {
                    e.Handled = true;
                    OpenSearch();
                }

                if (e.Key >= Key.D1 && e.Key <= Key.D5)
                {
                    Go((int)e.Key - (int)Key.D1);
                    e.Handled = true;
                }
            }

            if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.Space && page == 3 && !(Keyboard.FocusedElement is TextBox) && !(Keyboard.FocusedElement is Button) && !(Keyboard.FocusedElement is ComboBox))
            {
                e.Handled = true;
                ToggleClock();
            }
        }

        void Build()
        {
            ApplyTheme();
            SetTitleColor();
            root.Children.Clear();
            var shell = Put(root, G("84 *"));
            var left = G("*", "a * a");
            Put(shell, Box(left, rail, 0));
            var top = new StackPanel();
            Put(left, top);
            var logo = Box(I("logo", "#FFFFFF", 23), solid, 11, new Thickness(6));
            logo.HorizontalAlignment = HorizontalAlignment.Center;
            Put(top, logo, 0, 0, M(0, 22, 0, 5));
            Put(top, T("日序", 15, ink, true), 0, 0, M(0, 0, 0, 18)).HorizontalAlignment = HorizontalAlignment.Center;
            var nav = new StackPanel();
            Put(left, Scroll(nav), 0, 1);
            for (int i = 0; i < 5; i++)
            {
                int n = i;
                var p = new StackPanel();
                string fg = page == i ? blue : muted;
                Put(p, I(pageIcons[i], fg, 22));
                Put(p, T(pages[i], 13, fg, page == i), 0, 0, M(0, 5)).HorizontalAlignment = HorizontalAlignment.Center;
                if (i == 3)
                {
                    miniClock = Put(p, T("", 11, blue, true));
                    miniClock.HorizontalAlignment = HorizontalAlignment.Center;
                    miniClock.Visibility = Visibility.Collapsed;
                }

                var b = B(p, () => Go(n), page == i ? tint : null, null, M(1, 6, 1, 6), page == i ? "fill" : "plain", pages[i] + "   Ctrl + " + (i + 1));
                nav.SizeChanged += delegate
                {
                    var pad = root.ActualHeight < 590 ? 4 : 10;
                    b.Padding = M(1, pad, 1, pad);
                };
                Put(nav, b, 0, 0, M(9, 2, 9, 2));
            }

            var bot = Put(left, new StackPanel(), 0, 2);
            Put(bot, Icon("search", OpenSearch, "搜索   Ctrl + F", muted, 20), 0, 0, M(10, 2, 10, 6));
            Put(bot, Icon("set", Settings, "设置与数据", muted, 21), 0, 0, M(10, 0, 10, 20));
            host = Put(shell, G(), 1);
            shade = Put(root, G("* a"));
            shade.Background = C("#460F192D");
            shade.Visibility = Visibility.Collapsed;
            KeyboardNavigation.SetTabNavigation(shade, KeyboardNavigationMode.Cycle);
            shade.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == shade)
                    Dismiss();
            };
            toastText = T("", 14, "#FFFFFF");
            toastText.TextWrapping = TextWrapping.Wrap;
            toastBox = Put(root, Box(toastText, "#29354A", 8, M(17, 10, 17, 10)), 0, 0, M(20, 0, 20, 24));
            toastBox.VerticalAlignment = VerticalAlignment.Bottom;
            toastBox.MaxWidth = 620;
            toastBox.HorizontalAlignment = HorizontalAlignment.Center;
            toastBox.IsHitTestVisible = false;
            toastBox.Visibility = Visibility.Collapsed;
            RefreshPage();
        }

        void Go(int n)
        {
            page = n;
            ClearPane();
            Build();
        }

        void RefreshPage()
        {
            host.Children.Clear();
            timerValue = null;
            timerArc = null;
            if (page == 0)
                Tasks();
            else if (page == 1)
                Month();
            else if (page == 2)
                Quadrants();
            else if (page == 3)
                FocusView();
            else
                HabitView();
            ShowClock();
        }

        void Toast(string msg)
        {
            toastText.Text = msg;
            toastBox.Visibility = Visibility.Visible;
            toastTimer.Stop();
            if (!testing)
                toastTimer.Start();
        }

        bool Save()
        {
            if (testing)
                return true;
            try
            {
                Disk.Write(data, Disk.FileName, true);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "数据暂未写入磁盘。请保留窗口并导出备份。\n" + ex.Message, "日序 · 保存失败");
                return false;
            }
        }

        void RefreshSaved(string info = null)
        {
            bool ok = Save();
            RefreshPage();
            if (ok && info != null)
                Toast(info);
        }

        bool CanLeave()
        {
            return dirty == null || !dirty() || Ask("当前内容还没有保存。放弃这次编辑吗？");
        }

        void ClearPane()
        {
            dirty = null;
            shade.Children.Clear();
            shade.Visibility = Visibility.Collapsed;
            overlayClose = null;
            root.Children[0].IsEnabled = true;
        }

        void Dismiss()
        {
            if (!CanLeave())
                return;
            var a = overlayClose;
            ClearPane();
            if (a != null)
                a();
        }

        void Commit(string text = null, Action after = null)
        {
            ClearPane();
            RefreshSaved(text);
            if (after != null)
                after();
        }

        StackPanel Pane(string title, out Grid actions, Action back = null, int width = 430)
        {
            ClearPane();
            overlayClose = back;
            shade.Visibility = Visibility.Visible;
            root.Children[0].IsEnabled = false;
            var w = G("*", "a * a");
            w.Width = Math.Min(width, Math.Max(330, (ActualWidth > 100 ? ActualWidth : Width) - 70));
            w.Background = C(paper);
            Put(shade, w, 1);
            var bar = Put(w, G("a * a"), 0, 0, M(21, 20, 20, 12));
            if (back != null)
                Put(bar, Icon("left", Dismiss, "返回"), 0, 0, M(0, 0, 7));
            Put(bar, T(title, 21, ink, true), 1);
            Put(bar, Icon("close", () =>
            {
                if (CanLeave())
                    ClearPane();
            }, "关闭"), 2);
            var body = new StackPanel
            {
                Margin = M(26, 8, 25, 16)
            };
            Put(w, Scroll(body), 0, 1);
            actions = Put(w, G("* a a"), 0, 2, M(25, 10, 25, 21));
            return body;
        }

        void Buttons(Grid foot, Action save, string name = "保存", Action remove = null, string removeText = "删除")
        {
            if (remove != null)
            {
                var del = Put(foot, B(removeText, remove, null, red, M(7, 7, 7, 7)));
                del.HorizontalAlignment = HorizontalAlignment.Left;
            }

            Put(foot, B("取消", Dismiss, null, muted), 1, 0, M(0, 0, 9));
            Put(foot, ActionButton(name, save, null, true), 2).MinWidth = 82;
        }

        void Notify(string title, string text)
        {
            Toast(title + "　" + text);
            if (tray != null)
                tray.ShowBalloonTip(5000, title, text.Length > 180 ? text.Substring(0, 180) : text, Forms.ToolTipIcon.Info);
            if (data.Sound)
                System.Media.SystemSounds.Asterisk.Play();
        }

        DateTime lastScan = DateTime.MinValue;
        void Pulse()
        {
            if (!booted && !testing)
                return;
            var now = DateTime.Now;
            if (now.Date != today)
            {
                today = now.Date;
                RefreshPage();
            }

            if (data.Timer.Running && data.Timer.Mode != 1 && data.Timer.Read(DateTime.UtcNow) >= data.Timer.Limit)
            {
                var c = data.Timer;
                var end = c.SinceUtc.Value.AddSeconds(c.Limit - c.Accumulated);
                data.Stop(DateTime.UtcNow, true);
                if (data.AutoBreak && c.Mode == 0 && (DateTime.UtcNow - end).TotalMinutes < 1)
                    data.Timer.SinceUtc = DateTime.UtcNow;
                Save();
                if (page == 3)
                    RefreshPage();
                Notify(c.Mode == 0 ? "专注完成" : "休息结束", c.Mode == 0 ? "本轮已记录，休息 " + (data.Timer.Limit / 60) + " 分钟吧" : "可以开始下一轮专注了");
            }

            ShowClock();
            if ((now - lastScan).TotalSeconds < 8 && now >= lastScan)
                return;
            lastScan = now;
            bool changed = false;
            var list = new List<string>();
            foreach (var t in data.Live())
            {
                DateTime? stamp = t.Alert();
                if (!stamp.HasValue || stamp.Value > now || stamp.Value < now.AddHours(-12) || t.Sent == stamp.Value.ToString("s"))
                    continue;
                t.Sent = stamp.Value.ToString("s");
                changed = true;
                list.Add(t.At + "  " + t.Title);
            }

            foreach (var h in data.Habits.Where(h => h.Due(today) && h.Alarm.Length > 0 && !data.Complete(h, today)))
            {
                TimeSpan t;
                if (!Utils.ParseClock(h.Alarm, out t) || now < today.Add(t) || h.Sent == today.ToString("yyyyMMdd"))
                    continue;
                h.Sent = today.ToString("yyyyMMdd");
                changed = true;
                list.Add(h.Alarm + "  " + h.Title);
            }

            if (changed)
            {
                Save();
                Notify("日序提醒", String.Join("  ·  ", list));
            }
        }
    }
}
