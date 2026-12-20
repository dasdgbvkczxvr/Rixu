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
        DateTime cursor = DateTime.Today;
        bool byWeek;
        Grid DateBar(string name, Action prev, Action next, Action reset, Action jump)
        {
            var g = G("a a a a a");
            var b = B(T(name, 23, ink, true), jump, null, null, M(2, 4, 5, 4), "plain", "选择日期");
            Put(g, b);
            Put(g, Icon("left", prev, "上一个"), 1, 0, M(9));
            Put(g, Icon("right", next, "下一个"), 2);
            Put(g, ActionButton("今天", reset), 3, 0, M(7));
            return g;
        }

        void ShiftMonth(int i)
        {
            var d = byWeek ? cursor.AddDays(i * 7) : cursor.AddMonths(i);
            if (d.Year < 1901 || d.Year > 2199)
                return;
            cursor = d;
            RefreshPage();
        }

        void JumpDate(DateTime current, Action<DateTime> set)
        {
            Grid foot;
            var body = Pane("跳转日期", out foot, null, 360);
            var date = DateInput(current);
            Put(body, Field("选择年月日", date));
            var a = Put(body, G("a * a"), 0, 0, M(0, 18, 0, 16));
            int y = current.Year;
            var label = Put(a, T(y + " 年", 17, ink, true), 1);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            Put(a, Icon("left", () =>
            {
                y = Math.Max(y - 1, 1901);
                label.Text = y + " 年";
            }, "上一年"));
            Put(a, Icon("right", () =>
            {
                y = Math.Min(y + 1, 2199);
                label.Text = y + " 年";
            }, "下一年"), 2);
            var grid = Put(body, new UniformGrid { Columns = 3 });
            for (int i = 1; i <= 12; i++)
            {
                int m = i;
                Put(grid, B(m + " 月", () =>
                {
                    ClearPane();
                    set(new DateTime(y, m, 1));
                }, pane, ink, M(7, 12, 7, 12)), 0, 0, new Thickness(3));
            }

            Buttons(foot, () =>
            {
                if (date.SelectedDate.HasValue)
                {
                    ClearPane();
                    set(date.SelectedDate.Value);
                }
            }, "前往");
        }

        void Month()
        {
            var g = Put(host, G("*", "a 44 *"), 0, 0, M(24, 22, 24, 20));
            var head = Put(g, G("* a a a"));
            DateTime start = Utils.Monday(byWeek ? cursor : new DateTime(cursor.Year, cursor.Month, 1));
            var end = start.AddDays(6);
            string title = byWeek ? start.ToString(start.Year != end.Year ? "yyyy/M/d" : "M月d日") + " – " + end.ToString(start.Year != end.Year ? "yyyy/M/d" : "M月d日") : cursor.ToString("yyyy年M月");
            var dateBar = DateBar(title, () => ShiftMonth(-1), () => ShiftMonth(1), () =>
            {
                cursor = today;
                RefreshPage();
            }, () => JumpDate(cursor, d =>
            {
                cursor = d;
                RefreshPage();
            }));
            Put(head, dateBar);
            Put(head, Tabs(new[] { "月", "周" }, byWeek ? 1 : 0, n =>
            {
                byWeek = n == 1;
                RefreshPage();
            }), 1);
            Put(head, ActionButton("节日", FestivalList, "star"), 2, 0, M(11));
            Put(head, Icon("set", CalendarPrefs, "显示设置"), 3, 0, M(7));
            var header = Put(g, G("* * * * * * *"), 0, 1);
            for (int i = 0; i < 7; i++)
                Put(header, T("周" + week[i], 13, i >= 5 ? blue : muted, true), i, 0, M(11, 6));
            int weeks = byWeek ? 1 : Math.Max(5, ((new DateTime(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month)) - start).Days + 7) / 7);
            var days = G("*", String.Join(" ", Enumerable.Repeat("*", weeks)));
            var frame = Put(g, Box(days, paper, 0), 0, 2);
            frame.BorderThickness = M(1, 1, 0, 0);
            frame.BorderBrush = C(line);
            for (int w = 0; w < weeks; w++)
            {
                var dates = start.AddDays(w * 7);
                var row = Put(days, G("* * * * * * *"), 0, w);
                row.ClipToBounds = true;
                for (int j = 0; j < 7; j++)
                {
                    var d = dates.AddDays(j);
                    var right = d == today;
                    bool other = !byWeek && d.Month != cursor.Month;
                    var cell = G("*", "a *");
                    var b = B(cell, () =>
                    {
                        cursor = d;
                        DayPane(d);
                    }, right ? (night ? "#202F46" : "#F5F9FF") : other ? pane : paper, null, M(), "plain", Utils.Date(d) + "  ·  添加记录");
                    b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                    b.VerticalContentAlignment = VerticalAlignment.Stretch;
                    b.BorderThickness = new Thickness(0);
                    var edge = Put(row, Box(b, null, 0), j);
                    edge.BorderBrush = C(line);
                    edge.BorderThickness = M(0, 0, 1, 1);
                    var lineTop = Put(cell, G("a *"), 0, 0, M(6, 4, 4, 1));
                    var num = T(d.Day.ToString(), 14, right ? "#FFFFFF" : other ? weak : j > 4 ? blue : ink, right);
                    num.HorizontalAlignment = HorizontalAlignment.Center;
                    var dateMark = Put(lineTop, Box(num, right ? solid : null, 13));
                    dateMark.Width = 26;
                    dateMark.Height = 26;
                    var fs = data.Festivals.Where(f => f.On(d)).ToList();
                    if (fs.Count > 0)
                    {
                        string text = String.Join(" · ", fs.Select(f => f.Name == "感恩节" ? f.Region + f.Name : f.Name));
                        var t = Put(lineTop, T(text, 12, orange, true), 1, 0, M(3));
                        t.ToolTip = String.Join("\n", fs.Select(f => f.Label));
                        b.ToolTip = String.Join("    ", fs.Select(f => f.Label));
                    }
                }

                var layer = Put(row, G("* * * * * * *"), 0, 0, M(0, 32, 0, 0), 7);
                int cap = -1;
                Action render = () =>
                {
                    var n = Math.Max(1, (int)((row.ActualHeight - 35) / 23));
                    if (cap == n)
                        return;
                    cap = n;
                    PaintWeek(layer, dates, n);
                };
                row.SizeChanged += delegate
                {
                    render();
                };
            }
        }

        class Strip
        {
            public int A, B, Lane;
            public Entry E;
            public Habit H;
        }

        void PaintWeek(Grid grid, DateTime start, int room)
        {
            grid.Children.Clear();
            grid.RowDefinitions.Clear();
            for (int i = 0; i < room; i++)
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(23) });
            var end = start.AddDays(6);
            var bars = new List<Strip>();
            int[] used = new int[7];
            foreach (var e in data.Live().Where(x => x.From <= end && x.Last >= start).OrderByDescending(x => (x.Last.Value - x.From.Value).Days).ThenBy(x => x.Done).ThenBy(x => x.At).ThenBy(x => x.Type))
            {
                int a = Math.Max(0, (e.From.Value - start).Days), b = Math.Min(6, (e.Last.Value - start).Days);
                int lane = used.Skip(a).Take(b - a + 1).Max();
                bars.Add(new Strip { A = a, B = b, Lane = lane, E = e });
                for (int i = a; i <= b; i++)
                    used[i] = lane + 1;
            }

            if (data.ShowHabits)
                for (int i = 0; i < 7; i++)
                {
                    var date = start.AddDays(i);
                    foreach (var h in data.Habits.Where(h => h.Due(date) || h.Find(date) != null))
                        bars.Add(new Strip { A = i, B = i, Lane = used[i]++, H = h });
                }

            int[] more = new int[7];
            foreach (var x in bars)
            {
                var d = start.AddDays(x.A);
                var e = x.E;
                var h = x.H;
                if (x.Lane >= room || (x.Lane == room - 1 && used.Skip(x.A).Take(x.B - x.A + 1).Any(n => n > room)))
                {
                    for (int j = x.A; j <= x.B; j++)
                        more[j]++;
                    continue;
                }

                bool done = e != null ? e.Done : data.Complete(h, d);
                string name = e != null ? ((e.At != "" ? e.At + "  " : "") + e.Title) : h.Title;
                string fg = done ? weak : h != null ? green : e.Type == 2 ? muted : e.Type == 1 ? orange : blue;
                string bg = done ? hover : h != null ? softGreen : e.Type == 2 ? hover : e.Type == 1 ? softOrange : tint;
                var text = T((done ? "✓  " : h != null ? "○  " : "") + name, 12, fg);
                if (done)
                    text.TextDecorations = TextDecorations.Strikethrough;
                var b = B(text, () =>
                {
                    if (e != null)
                        EditEntry(e, e.Type, e.From);
                    else if (d <= today)
                        LogHabit(h, d, null);
                    else
                        EditHabit(h);
                }, bg, fg, M(6, 0, 4, 0), "fill", name);
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                Put(grid, b, x.A, x.Lane, M(4, 1, 4, 1), x.B - x.A + 1);
            }

            for (int i = 0; i < 7; i++)
                if (more[i] > 0)
                {
                    var d = start.AddDays(i);
                    var b = B("另有 " + more[i] + " 项", () => DayPane(d), null, muted, M(5, 0, 0, 0));
                    b.FontSize = 12;
                    b.HorizontalContentAlignment = HorizontalAlignment.Left;
                    Put(grid, b, i, room - 1, M(3, 0, 3, 0));
                }
        }

        void CalendarPrefs()
        {
            Grid foot;
            var s = Pane("日历显示", out foot, null, 360);
            var show = Put(s, Check("在日历中显示习惯", data.ShowHabits));
            Put(s, Paragraph("关闭后，习惯仍会显示在任务首页和每日详情中。"), 0, 0, M(0, 6, 0, 15));
            Put(s, ActionButton("管理文化节日", FestivalList, "star"));
            Buttons(foot, () =>
            {
                data.ShowHabits = show.IsChecked == true;
                Commit();
            });
        }

        void DayPane(DateTime d)
        {
            Action again = () => DayPane(d);
            Grid foot;
            var w = Pane(Utils.Date(d) + "  " + Utils.Day(d), out foot, null, 450);
            var fs = data.Festivals.Where(f => f.On(d)).ToList();
            foreach (var f in fs)
            {
                var b = B(f.Label, () => EditFestival(f, again, d), softOrange, orange);
                b.HorizontalAlignment = HorizontalAlignment.Left;
                Put(w, b, 0, 0, M(0, 0, 0, 9));
            }

            var line = Put(w, G("* a"), 0, 0, M(0, 4, 0, 10));
            var choice = Combo(new[] { "备注", "任务", "事件" }, 0);
            choice.Width = 105;
            Put(line, choice);
            choice.HorizontalAlignment = HorizontalAlignment.Left;
            var title = Input("", 40, 15);
            int[] kinds =
            {
                2,
                0,
                1
            };
            Action full = () => EditEntry(null, kinds[choice.SelectedIndex], d, again, "", 0, "", title.Text);
            Put(line, B("日期范围和提醒", full, null, blue), 1);
            Put(w, Hint(title, "写下这一天的安排或想法"));
            LaterFocus(title);
            Action quick = () =>
            {
                if (String.IsNullOrWhiteSpace(title.Text))
                {
                    title.Focus();
                    Toast("请先输入内容");
                    return;
                }

                data.Entries.Insert(0, new Entry { Title = title.Text.Trim(), From = d, Type = kinds[choice.SelectedIndex] });
                Commit("已记录在 " + Utils.Date(d), again);
            };
            Enter(title, quick);
            var btns = Put(w, G("* a"), 0, 0, M(0, 9, 0, 12));
            Put(btns, T("按 Enter 快速保存", 12, weak));
            Put(btns, ActionButton("添加", quick, "plus", true), 1);
            Put(w, Rule());
            var entries = data.Live().Where(x => x.On(d)).OrderBy(x => x.At).ToList();
            if (entries.Count > 0)
            {
                Section(w, "当天记录", entries.Count);
                foreach (var e in entries)
                    Put(w, EntryRow(e, again, true));
            }

            var hs = data.Habits.Where(x => x.Due(d) || x.Find(d) != null || data.Seconds(x.Id, d) > 0).ToList();
            if (hs.Any())
            {
                Section(w, "习惯");
                foreach (var h in hs)
                    Put(w, HabitLine(h, d, again));
            }

            var rec = data.Records.Where(r => r.Day == d).OrderByDescending(r => r.Start).ToList();
            if (rec.Any())
            {
                Section(w, "专注  ·  " + Utils.Length(rec.Sum(r => r.Seconds)));
                foreach (var r in rec)
                    Put(w, RecordLine(r));
            }

            if (!entries.Any() && !hs.Any() && !rec.Any())
                Empty(w, "cal", "这一天还没有安排", "", 28);
            Put(foot, B("添加节日", () => EditFestival(null, again, d), null, orange), 0).HorizontalAlignment = HorizontalAlignment.Left;
            Put(foot, ActionButton("完成", Dismiss), 2);
            dirty = () => title.Text.Trim().Length > 0;
        }
    }
}
