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
        StrokePath timerValue;
        StrokePath timerArc;
        string[] modes =
        {
            "番茄计时",
            "正计时",
            "短休息",
            "长休息"
        };
        void ShowClock()
        {
            var c = data.Timer;
            int n = c.Read(DateTime.UtcNow);
            int away = c.Mode == 1 ? n : Math.Max(0, c.Limit - n);
            string str = Utils.Reading(away);
            if (miniClock != null)
            {
                miniClock.Visibility = c.Active ? Visibility.Visible : Visibility.Collapsed;
                miniClock.Text = str;
            }

            if (timerValue == null || timerArc == null)
                return;
            if ((timerValue.Tag as string) == str)
                return;
            timerValue.Tag = str;
            System.Windows.Automation.AutomationProperties.SetName(timerValue, str);
            var glyphs = new FormattedText(str, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 60, C(ink), 1.0);
            var shape = glyphs.BuildGeometry(new Point());
            shape.Freeze();
            timerValue.Width = str.Length > 5 ? 202 : 153;
            timerValue.Height = str.Length > 5 ? 38 : 46;
            timerValue.Data = shape;
            double ratio = c.Mode == 1 ? (n % 3600) / 3600.0 : (double)n / Math.Max(1, c.Limit);
            if (ratio <= 0)
            {
                timerArc.Data = null;
                return;
            }

            double angle = Math.Min(.999999, ratio) * 2 * Math.PI;
            var geom = new StreamGeometry();
            using (var context = geom.Open())
            {
                context.BeginFigure(new Point(150, 9), false, false);
                context.ArcTo(new Point(150 + 141 * Math.Sin(angle), 150 - 141 * Math.Cos(angle)), new Size(141, 141), 0, ratio > .5, SweepDirection.Clockwise, true, false);
            }

            geom.Freeze();
            timerArc.Data = geom;
        }

        void ToggleClock()
        {
            var c = data.Timer;
            if (c.Running)
                c.Pause(DateTime.UtcNow);
            else
                c.SinceUtc = DateTime.UtcNow;
            RefreshSaved();
        }

        bool KeepWork()
        {
            if (!data.Timer.Active)
                return true;
            if (!Ask(data.Timer.Mode > 1 ? "结束当前休息？" : "结束当前专注并保存已计时的部分？"))
                return false;
            data.Stop(DateTime.UtcNow, false);
            return true;
        }

        void LinkClock(string id, string title)
        {
            if (data.Timer.Link != id || data.Timer.Mode > 1)
            {
                if (!KeepWork())
                    return;
                data.ResetClock(data.Timer.Mode == 1 ? 1 : 0);
                data.Timer.Link = id;
                data.Timer.Title = title;
                Save();
            }

            ClearPane();
            Go(3);
        }

        void ClockSelection()
        {
            Grid foot;
            var p = Pane("关联专注", out foot);
            var none = Put(p, B("不关联，独立计时", () => LinkClock("", ""), tint, blue));
            none.HorizontalContentAlignment = HorizontalAlignment.Left;
            var hs = data.Habits.Where(h => h.Due(today)).ToList();
            if (hs.Any())
            {
                Section(p, "今日习惯");
                foreach (var h in hs)
                {
                    var r = Put(p, B(T(h.Title + (h.Unit == 2 ? "    ·    " + data.Value(h, today) + " / " + h.Target + " 分钟" : ""), 14), () => LinkClock(h.Id, h.Title)));
                    r.HorizontalContentAlignment = HorizontalAlignment.Left;
                }
            }

            var es = data.Live().Where(e => e.IsTask && !e.Done).OrderByDescending(e => e.On(today)).ToList();
            if (es.Any())
            {
                Section(p, "任务与计划");
                foreach (var e in es)
                {
                    var r = Put(p, B(T(e.Title), () => LinkClock(e.Id, e.Title)));
                    r.HorizontalContentAlignment = HorizontalAlignment.Left;
                }
            }

            Put(foot, ActionButton("新建任务", () => EditEntry(null, 0, today, ClockSelection), "plus"), 2);
        }

        FrameworkElement RecordLine(Session s)
        {
            var r = G("a * a");
            r.MinHeight = 42;
            Put(r, I(s.Round ? "timer" : "clock", s.Round ? blue : weak, 16), 0, 0, M(0, 0, 9));
            var title = Put(r, T((s.Title == "" ? (s.Mode == 0 ? "番茄专注" : "自由专注") : s.Title), 13, ink), 1);
            title.ToolTip = title.Text;
            Put(r, T(s.Start.ToString("HH:mm") + "   ·   " + Utils.Length(s.Seconds), 12, weak), 2, 0, M(6));
            return r;
        }

        void FocusView()
        {
            var c = data.Timer;
            var g = Put(host, G("1.45* *", "a *"), 0, 0, M(28, 25, 28, 22));
            Put(g, Head("番茄钟", "", ActionButton("计时设置", ClockSettings, "set")), 0, 0, M(0, 0, 0, 20), 2);
            var l = Put(g, G("*", "a a * a a"), 0, 1, M(0, 6, 24, 18));
            var tabs = Put(l, Tabs(modes, c.Mode, n =>
            {
                if (n == c.Mode || !KeepWork())
                    return;
                data.ResetClock(n);
                RefreshSaved();
            }));
            tabs.HorizontalAlignment = HorizontalAlignment.Center;
            string label = c.Title == "" ? "选择任务或习惯" : c.Title;
            var lbl = G("a * a");
            Put(lbl, I(c.Mode > 1 ? "sun" : "tasks", c.Mode > 1 ? green : muted, 16));
            Put(lbl, T(c.Mode > 1 ? "休息时间" : label, 14, muted), 1, 0, M(8, 0, 7));
            if (c.Mode <= 1)
                Put(lbl, I("down", muted, 14), 2);
            var choose = Put(l, B(lbl, () =>
            {
                if (c.Mode < 2)
                    ClockSelection();
            }, null, null, M(10, 7, 10, 7)), 0, 1, M(0, 18, 0, 0));
            choose.HorizontalAlignment = HorizontalAlignment.Center;
            choose.MaxWidth = 365;
            string tone = c.Mode > 1 ? green : blue;
            var panel = new Grid
            {
                Width = 300,
                Height = 300
            };
            Put(panel, new Ellipse { Stroke = C(hover), StrokeThickness = 6, Margin = new Thickness(6) });
            timerArc = Put(panel, new StrokePath { Stroke = C(tone), StrokeThickness = 6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            var dot = Put(panel, new Ellipse { Fill = C(tone), Width = 9, Height = 9, VerticalAlignment = VerticalAlignment.Top, Margin = M(0, 4.5) });
            var stack = Put(panel, new StackPanel { VerticalAlignment = VerticalAlignment.Center });
            timerValue = Put(stack, new StrokePath { Fill = C(ink), Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center }, 0, 0, M(0, 12));
            Put(stack, T(c.Running ? (c.Mode > 1 ? "正在休息" : "专注中") : c.Active ? "已暂停" : c.Mode == 1 ? "准备计时" : modes[c.Mode], 14, muted), 0, 0, M(0, 15, 0, 4)).HorizontalAlignment = HorizontalAlignment.Center;
            var view = Put(l, new Viewbox { Child = panel, Stretch = Stretch.Uniform, MaxHeight = 344, MaxWidth = 344 }, 0, 2, M(12, 12, 12, 20));
            var controls = Put(l, Row(), 0, 3);
            controls.HorizontalAlignment = HorizontalAlignment.Center;
            var start = Put(controls, ActionButton(c.Running ? "暂停" : c.Active ? "继续" : "开始", ToggleClock, c.Running ? "pause" : "play", true));
            start.MinWidth = 145;
            start.Height = 44;
            if (c.Active || c.Mode > 1)
            {
                var stop = Put(controls, ActionButton(c.Mode > 1 ? "跳过休息" : "结束并记录", () =>
                {
                    data.Stop(DateTime.UtcNow, false);
                    RefreshSaved(c.Mode > 1 ? "休息结束" : "已记录本次专注");
                }), 0, 0, M(10));
                stop.Height = 44;
                if (c.Active)
                    Put(controls, Icon("reset", () =>
                    {
                        if (Ask("放弃本次计时并重置？"))
                        {
                            data.ResetClock(c.Mode);
                            RefreshSaved();
                        }
                    }, "放弃本次计时"), 0, 0, M(6));
            }

            var dots = Put(l, Row(), 0, 4, M(0, 21, 0, 0));
            dots.HorizontalAlignment = HorizontalAlignment.Center;
            for (int i = 0; i < 4; i++)
            {
                var circle = Put(dots, new Ellipse { Width = 8, Height = 8, Fill = C(i < data.RoundCount % 4 ? blue : line) }, 0, 0, new Thickness(3));
            }

            Put(dots, T("每 4 轮长休息", 12, weak), 0, 0, M(8));
            var right = G("*", "a a a *");
            Put(g, Box(right, pane, 13, new Thickness(20)), 1, 1);
            Put(right, T("专注概览", 17, ink, true));
            var stats = Put(right, G("* *", "a a"), 0, 1, M(0, 18, 0, 10));
            var records = data.Records;
            var todayRows = records.Where(x => x.Day == today).ToList();
            string[] headings =
            {
                "今日番茄",
                "今日专注",
                "累计番茄",
                "累计专注"
            };
            string[] values =
            {
                todayRows.Count(x => x.Round).ToString(),
                Utils.Length(todayRows.Sum(x => x.Seconds)),
                records.Count(x => x.Round).ToString(),
                Utils.Length(records.Sum(x => x.Seconds))
            };
            for (int k = 0; k < 4; k++)
            {
                var item = Put(stats, new StackPanel(), k % 2, k / 2, M(0, 0, 5, 16));
                Put(item, T(headings[k], 12, muted));
                Put(item, T(values[k], values[k].Length > 8 ? 16 : 21, k < 2 ? blue : ink, true), 0, 0, M(0, 3));
            }

            var sub = Put(right, new StackPanel(), 0, 2);
            Put(sub, Rule());
            Put(sub, T("专注记录", 16, ink, true), 0, 0, M(0, 15, 0, 7));
            var log = new StackPanel();
            Put(right, Scroll(log), 0, 3);
            if (!records.Any())
                Put(log, Paragraph("完成一轮或主动结束计时后，专注时间会显示在这里。"), 0, 0, M(0, 10));
            foreach (var group in records.OrderByDescending(x => x.Start).Take(200).GroupBy(x => x.Day))
            {
                var day = group.Key;
                var b = Put(log, B(T(day == today ? "今天" : Utils.Date(day), 12, muted, true), () => DayPane(day), null, null, M(0, 4, 4, 4)), 0, 0, M(0, 7));
                b.HorizontalAlignment = HorizontalAlignment.Left;
                foreach (var r in group)
                    Put(log, RecordLine(r));
            }

            ShowClock();
        }

        void ClockSettings()
        {
            Grid foot;
            var p = Pane("番茄钟设置", out foot);
            var work = Input(data.Work.ToString());
            var rest = Input(data.Short.ToString());
            var big = Input(data.Long.ToString());
            Put(p, Field("专注时长  ·  分钟", work));
            Put(p, Pair(Field("短休息  ·  分钟", rest), Field("长休息  ·  分钟", big)));
            var auto = Put(p, Check("每轮完成后自动开始休息", data.AutoBreak));
            var sound = Put(p, Check("开启提醒声音", data.Sound));
            Put(p, Paragraph("每完成 4 轮安排一次长休息。修改时长会在下一次计时生效。"), 0, 0, M(0, 12));
            Buttons(foot, () =>
            {
                int a, b, c;
                if (!Number(work, 1, 240, out a) || !Number(rest, 1, 120, out b) || !Number(big, 1, 120, out c))
                    return;
                data.Work = a;
                data.Short = b;
                data.Long = c;
                data.AutoBreak = auto.IsChecked == true;
                data.Sound = sound.IsChecked == true;
                if (!data.Timer.Active)
                    data.ResetClock(data.Timer.Mode);
                Commit("计时设置已更新");
            });
        }
    }
}
