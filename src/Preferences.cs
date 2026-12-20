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
        bool StartupActive()
        {
            try
            {
                var value = Registry.GetValue(@"HKEY_CURRENT_USER\" + RunKey, "RiXuPlanner", "") as string;
                return !String.IsNullOrEmpty(value) && value.Trim('"').Equals(exePath, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        void Settings()
        {
            Grid foot;
            var p = Pane("设置", out foot);
            var theme = Combo(new[] { "跟随系统", "浅色", "深色" }, data.Theme);
            Put(p, Field("外观", theme));
            bool started = !testing && StartupActive();
            var auto = Put(p, Check("登录 Windows 时启动日序", started));
            var trayOpt = Put(p, Check("点击关闭按钮时收至系统托盘", data.Tray));
            var hot = Put(p, Check("全局快速记录    Ctrl + Alt + N", data.Hotkey));
            var sound = Put(p, Check("提醒时播放提示音", data.Sound));
            Put(p, Paragraph("到点提醒需要日序保持运行。托盘图标的右键菜单可以彻底退出。"), 0, 0, M(1, 7, 0, 13));
            Put(p, Rule());
            Section(p, "本地数据");
            Put(p, Paragraph("更改会自动保存。除了上一版数据，还保留最近 14 个有改动日期的备份。导出的副本包含任务、习惯、打卡日志和专注记录。"));
            var buttons = Put(p, Row(), 0, 0, M(0, 12, 0, 6));
            Put(buttons, ActionButton("导出备份", Export));
            Put(buttons, ActionButton("从备份恢复", Import), 0, 0, M(9));
            var b = Put(p, B("打开数据文件夹", () =>
            {
                if (Save())
                    System.Diagnostics.Process.Start("explorer.exe", "\"" + Disk.Root + "\"");
            }, null, blue, M(0, 6, 0, 6)));
            b.HorizontalAlignment = HorizontalAlignment.Left;
            Put(p, Rule(), 0, 0, M(0, 14));
            Section(p, "快捷键");
            Put(p, Paragraph("Ctrl + 1 至 5   切换页面\nCtrl + N   新建任务      Ctrl + F   搜索\nEsc   返回上一步"));
            Put(p, T("日序   1.0   ·   本地版", 12, weak), 0, 0, M(0, 24));
            Buttons(foot, () =>
            {
                if (!testing && started != (auto.IsChecked == true))
                {
                    try
                    {
                        using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                        {
                            if (auto.IsChecked == true)
                                key.SetValue("RiXuPlanner", "\"" + exePath + "\"");
                            else
                                key.DeleteValue("RiXuPlanner", false);
                        }
                    }
                    catch (Exception ex)
                    {
                        Toast("无法修改开机设置：" + ex.Message);
                        return;
                    }
                }

                data.Tray = trayOpt.IsChecked == true;
                data.Hotkey = hot.IsChecked == true;
                data.Theme = theme.SelectedIndex;
                data.Sound = sound.IsChecked == true;
                ClearPane();
                Build();
                if (Save())
                    Toast("设置已保存");
                Keys();
            });
        }

        void Export()
        {
            var dialog = new SaveFileDialog
            {
                Title = "导出日序备份",
                Filter = "日序备份 (*.xml)|*.xml",
                FileName = "日序备份-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".xml"
            };
            if (dialog.ShowDialog(this) != true)
                return;
            try
            {
                if (Path.GetFullPath(dialog.FileName).Equals(Path.GetFullPath(Disk.FileName), StringComparison.OrdinalIgnoreCase))
                {
                    Toast("请另选一个位置存放备份");
                    return;
                }

                Disk.Write(data, dialog.FileName, false);
                Toast("已导出备份");
            }
            catch (Exception ex)
            {
                Toast("导出失败：" + ex.Message);
            }
        }

        void Import()
        {
            var dialog = new OpenFileDialog
            {
                Title = "选择日序备份",
                Filter = "日序数据 (*.xml;*.bak)|*.xml;*.bak",
                InitialDirectory = Disk.Root
            };
            if (dialog.ShowDialog(this) != true)
                return;
            try
            {
                var incoming = Disk.Read(dialog.FileName);
                if (!Ask("备份内有 " + incoming.Entries.Count + " 条记录、" + incoming.Habits.Count + " 个习惯。恢复会替换当前内容，并先保存一份恢复前的备份。是否继续？"))
                    return;
                Disk.Write(data, Path.Combine(Disk.Root, "before-import-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + ".xml"), false);
                if (incoming.Timer.Running)
                    incoming.Timer.SinceUtc = null;
                incoming.Hotkey = data.Hotkey;
                incoming.Tray = data.Tray;
                Disk.Write(incoming, Disk.FileName, true);
                data = incoming;
                ClearPane();
                list = "今天";
                folder = "";
                habitFilter = "";
                archivedView = false;
                Go(0);
                Toast("已恢复备份");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法恢复此文件。\n" + ex.Message, "日序");
            }
        }
    }
}
