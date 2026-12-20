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
        DateTime habitDate = DateTime.Today;
        string habitFilter = "";
        bool archivedView;
        FrameworkElement HabitLine(Habit h, DateTime d, Action after = null)
        {
            var g = G("a * a a");
            g.MinHeight = 49;
            int v = data.Value(h, d);
            bool done = v >= h.Target;
            var box = Put(g, TickBox(done, green, () => Hit(h, d, after), true), 0, 0, M(0, 0, 4));
            box.IsEnabled = d <= today;
            var label = Put(g, B(T(h.Title, 15, done ? weak : ink), () =>
            {
                if (d <= today)
                    LogHabit(h, d, after);
                else
                    EditHabit(h, after);
            }, null, null, M(3, 6, 5, 6)), 1);
            label.HorizontalContentAlignment = HorizontalAlignment.Left;
            var stat = h.Unit == 0 ? (done ? "已完成" : h.Frequency) : v + " / " + h.Target + " " + h.Suffix;
            Put(g, T(stat, 12, done ? green : muted), 2, 0, M(4, 0, 7));
            if (d == today)
                Put(g, Icon("timer", () => LinkClock(h.Id, h.Title), "为此习惯专注", weak, 17), 3);
            var b = Box(g, null, 0);
            b.BorderBrush = C(line);
            b.BorderThickness = M(0, 0, 0, 1);
            return b;
        }

        void Hit(Habit h, DateTime d, Action after = null)
        {
            if (d > today)
            {
                Toast("未来的习惯还不能打卡");
                return;
            }

            if (h.Unit != 0 || h.Ask)
            {
                LogHabit(h, d, after);
                return;
            }

            data.SetValue(h, d, data.Complete(h, d) ? 0 : 1);
            RefreshSaved();
            if (after != null)
                after();
        }

        void LogHabit(Habit h, DateTime d, Action after, bool complete = false)
        {
            Grid foot;
            var p = Pane("打卡记录", out foot, after);
            var name = Put(p, Paragraph(h.Title, 18));
            name.FontWeight = FontWeights.SemiBold;
            name.Foreground = C(ink);
            Put(p, T(Utils.Date(d) + "   " + Utils.Day(d) + "   ·   " + h.Frequency, 13, muted), 0, 0, M(0, 6, 0, 23));
            int v = data.Value(h, d);
            var input = Input(v.ToString());
            var m = h.Find(d);
            var check = Check("当天已完成", complete || v >= h.Target || (h.Unit == 0 && h.Ask && v == 0 && m == null));
            if (h.Unit == 0)
                Put(p, check);
            else
            {
                Put(p, Field("当天累计" + (h.Unit == 1 ? "次数" : "分钟数") + "  ·  目标 " + h.Target + " " + h.Suffix, input));
                var controls = Put(p, new WrapPanel(), 0, 0, M(0, 0, 0, 14));
                foreach (int j in (h.Unit == 2 ? new[]
                {
                    5,
                    15,
                    25
                }

                : new[]
                {
                    1,
                    2,
                    5
                }

                ))
                {
                    int n = j;
                    Put(controls, B("＋" + n, () =>
                    {
                        int old;
                        if (int.TryParse(input.Text, out old) && old >= 0 && old < 1000000)
                            input.Text = (old + n).ToString();
                    }, tint, blue), 0, 0, M(0, 0, 6));
                }

                Put(controls, B("达标", () => input.Text = h.Target.ToString(), softGreen, green));
                if (h.Unit == 2)
                    Put(p, Paragraph("含已记录的专注时间 " + Utils.Length(data.Seconds(h.Id, d)) + "。保存后，新的专注时间会继续累加。"), 0, 0, M(0, 0, 0, 12));
            }

            var note = Memo(m == null ? "" : m.Log, 140);
            Put(p, Field("打卡日志  ·  可选", note), 0, 0, M(0, 10));
            Action save = () =>
            {
                int n = check.IsChecked == true ? 1 : 0;
                if (h.Unit != 0 && !Number(input, 0, 1000000, out n))
                    return;
                data.SetValue(h, d, n);
                h.Get(d).Log = note.Text.TrimEnd();
                Commit("已更新打卡", after);
            };
            Action clear = () =>
            {
                data.SetValue(h, d, 0);
                Commit("已撤销当天打卡", after);
            };
            Buttons(foot, save, "保存", v > 0 ? clear : null, "撤销打卡");
            dirty = () => note.Text.Replace("\r\n", "\n") != (m == null ? "" : m.Log).Replace("\r\n", "\n") || input.Text != v.ToString();
        }

        void HabitView()
        {
            var start = Utils.Monday(habitDate);
            DateTime end = start.AddDays(6);
            var g = Put(host, G("*", "a a a *"), 0, 0, M(30, 26, 30, 18));
            var btns = ActionButton(archivedView ? "进行中" : "已归档", () =>
            {
                archivedView = !archivedView;
                habitFilter = "";
                RefreshPage();
            });
            Put(g, Head(archivedView ? "已归档的习惯" : "习惯", start.ToString("yyyy年M月d日") + " – " + end.ToString("M月d日"), Icon("left", () =>
            {
                if (habitDate.Year > 1901)
                    habitDate = habitDate.AddDays(-7);
                RefreshPage();
            }, "上一周"), ActionButton("本周", () =>
            {
                habitDate = today;
                RefreshPage();
            }), Icon("right", () =>
            {
                if (habitDate.Year < 2199)
                    habitDate = habitDate.AddDays(7);
                RefreshPage();
            }, "下一周"), data.Habits.Any(h => h.Archived.HasValue) ? btns : null, ActionButton("添加习惯", () => EditHabit(null), "plus", true)));
            var filtered = data.Habits.Where(h => h.Archived.HasValue == archivedView).ToList();
            var groups = filtered.Select(h => h.Group).Where(name => name != "").Distinct().ToList();
            if (!groups.Contains(habitFilter))
                habitFilter = "";
            if (groups.Any())
            {
                var bar = Put(g, new WrapPanel(), 0, 1, M(0, 16, 0, 0));
                foreach (var text in new[]
                {
                    ""
                }.Concat(groups))
                {
                    var group = text;
                    var tab = B(group == "" ? "全部" : group, () =>
                    {
                        habitFilter = group;
                        RefreshPage();
                    }, group == habitFilter ? tint : null, group == habitFilter ? blue : muted, M(12, 5, 12, 5));
                    tab.FontSize = 13;
                    tab.MaxWidth = 190;
                    Put(bar, tab, 0, 0, M(0, 1, 5, 1));
                }
            }

            string cols = "3.4* * * * * * * * 54";
            var header = Put(g, G(cols), 0, 2, M(0, 22, 16, 10));
            Put(header, T("习惯与目标", 13, weak, true), 0, 0, M(4));
            for (int i = 0; i < 7; i++)
            {
                var d = start.AddDays(i);
                bool active = d == today;
                var s = Put(header, new StackPanel(), i + 1);
                Put(s, T("周" + week[i], 12, active ? blue : weak), 0, 0, M(0, 0, 0, 4)).HorizontalAlignment = HorizontalAlignment.Center;
                var n = T(d.Day.ToString(), 15, active ? "#FFFFFF" : ink, true);
                n.HorizontalAlignment = HorizontalAlignment.Center;
                var b = Put(s, Box(n, active ? solid : null, 14));
                b.Width = b.Height = 28;
            }

            Put(header, T("本周", 12, muted), 8).HorizontalAlignment = HorizontalAlignment.Center;
            var body = new StackPanel
            {
                Margin = M(0, 0, 16, 0)
            };
            Put(g, Scroll(body), 0, 3);
            Put(body, Rule());
            if (!filtered.Any())
            {
                Empty(body, "habit", "还没有习惯", "每天或按指定日期重复，完成后直接打卡", 50);
                return;
            }

            foreach (var h in filtered.Where(h => habitFilter == "" || h.Group == habitFilter))
            {
                var a = Put(body, G(cols));
                a.MinHeight = 82;
                string title = h.Title;
                var info = new StackPanel();
                Put(info, T(title, 15, ink, true));
                string freq = h.Frequency + (h.Unit == 0 ? "" : "  ·  " + h.Target + " " + h.Suffix);
                if (h.Start > end)
                    freq = Utils.Date(h.Start) + " 开始";
                else if (h.End < start)
                    freq = "已结束";
                Put(info, T(freq, 12, muted), 0, 0, M(0, 4));
                var button = Put(a, B(info, () => EditHabit(h), null, null, M(4, 6, 5, 6), "plain", "编辑习惯和查看历史"));
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                int due = 0, comp = 0;
                for (int i = 0; i < 7; i++)
                {
                    var d = start.AddDays(i);
                    int v = data.Value(h, d);
                    bool ok = v >= h.Target;
                    if (!h.Due(d) && h.Find(d) == null && v == 0)
                    {
                        Put(a, T("·", 18, weak), i + 1).HorizontalAlignment = HorizontalAlignment.Center;
                        continue;
                    }

                    due++;
                    if (ok)
                        comp++;
                    var b = TickBox(ok, d == today ? blue : line, () => Hit(h, d), true);
                    var circle = (Border)b.Content;
                    circle.Width = circle.Height = 28;
                    circle.CornerRadius = new CornerRadius(14);
                    circle.BorderThickness = new Thickness(1.5);
                    if (ok)
                    {
                        circle.Background = C(green);
                        circle.BorderBrush = C(green);
                    }
                    else if (v > 0)
                    {
                        var val = T(Math.Min(99, (int)((double)v * 100 / h.Target)) + "%", 10, green, true);
                        circle.Child = val;
                        circle.Width = circle.Height = 32;
                        circle.CornerRadius = new CornerRadius(16);
                        val.HorizontalAlignment = HorizontalAlignment.Center;
                        circle.Background = C(softGreen);
                        circle.BorderBrush = C(green);
                    }

                    b.ToolTip = Utils.Date(d) + (h.Unit == 0 ? (ok ? "  已完成" : "  未打卡") : "   " + v + " / " + h.Target + " " + h.Suffix);
                    b.IsEnabled = d <= today;
                    var btn = Put(a, b, i + 1);
                    btn.HorizontalAlignment = HorizontalAlignment.Center;
                }

                Put(a, T(comp + " / " + due, 13, due > 0 && comp == due ? green : muted, true), 8).HorizontalAlignment = HorizontalAlignment.Center;
                Put(body, Rule());
            }
        }

        void EditHabit(Habit existing, Action after = null)
        {
            bool create = existing == null;
            var h = existing ?? new Habit();
            Grid foot;
            var w = Pane(create ? "添加习惯" : "编辑习惯", out foot, after, 455);
            var title = Input(h.Title, 42, 16);
            Put(w, Field("习惯名称", Hint(title, "例如  学习英语")));
            if (create)
                LaterFocus(title);
            var freq = Combo(new[] { "每天", "周一至周五", "周末", "指定星期", "每隔若干天" }, h.Interval > 1 ? 4 : h.WeekMask == 127 ? 0 : h.WeekMask == 62 ? 1 : h.WeekMask == 65 ? 2 : 3);
            var group = Input(h.Group);
            Put(w, Pair(Field("频率", freq), Field("分组  ·  可选", Hint(group, "例如  学习"))));
            var every = Input(h.Interval.ToString());
            var everyBlock = Put(w, Field("每多少天执行一次", every));
            var strip = Put(w, new UniformGrid { Columns = 7 }, 0, 0, M(0, 0, 0, 16));
            int mask = h.WeekMask;
            Action maskPaint = null;
            maskPaint = () =>
            {
                strip.Children.Clear();
                for (int i = 0; i < 7; i++)
                {
                    int bit = 1 << ((i + 1) % 7);
                    bool on = (mask & bit) != 0;
                    Put(strip, B(week[i], () =>
                    {
                        mask ^= bit;
                        maskPaint();
                    }, on ? tint : pane, on ? blue : weak, M(2, 7, 2, 7)), 0, 0, M(2, 0, 2));
                }
            };
            maskPaint();
            var unit = Combo(new[] { "当天打卡", "累计次数", "累计时长（分钟）" }, h.Unit);
            var target = Input(h.Target.ToString());
            var goalField = Field("每日目标", target);
            Put(w, Pair(Field("目标类型", unit), goalField));
            if (h.Marks.Any() || data.Records.Any(r => r.Link == h.Id))
            {
                unit.IsEnabled = false;
                unit.ToolTip = "已有记录，保留原有单位";
            }

            var begin = DateInput(h.Start);
            var end = DateInput(h.End);
            Put(w, Pair(Field("开始日期", begin), Field("结束日期  ·  留空为长期", end)));
            var alarm = Input(h.Alarm);
            Put(w, Field("定时提醒  ·  可选", Hint(alarm, "例如 09:00")));
            var log = Put(w, Check("打卡时打开日志", h.Ask));
            Action update = () =>
            {
                strip.Visibility = freq.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
                everyBlock.Visibility = freq.SelectedIndex == 4 ? Visibility.Visible : Visibility.Collapsed;
                goalField.Visibility = unit.SelectedIndex == 0 ? Visibility.Hidden : Visibility.Visible;
            };
            update();
            unit.SelectionChanged += delegate
            {
                update();
                if (create)
                    target.Text = unit.SelectedIndex == 2 ? "25" : "1";
            };
            freq.SelectionChanged += delegate
            {
                update();
            };
            if (!create)
            {
                var rec = h.Marks.Select(m => m.Day).Concat(data.Records.Where(r => r.Link == h.Id).Select(r => r.Day)).Distinct().OrderByDescending(d => d).ToList();
                int n = rec.Count(d => data.Complete(h, d));
                int streak = 0;
                for (var d = today; d >= h.Start && d >= today.AddYears(-25); d = d.AddDays(-1))
                {
                    if (!h.Due(d))
                        continue;
                    if (data.Complete(h, d))
                        streak++;
                    else if (d < today)
                        break;
                }

                Section(w, "累计完成 " + n + " 天    ·    连续 " + streak + " 天");
                foreach (var day in rec.Take(20))
                {
                    var dt = day;
                    var m = h.Find(dt);
                    string txt = Utils.Date(dt) + "     " + (h.Unit == 0 ? (data.Complete(h, dt) ? "完成" : "未完成") : data.Value(h, dt) + " " + h.Suffix);
                    if (m != null && m.Log != "")
                        txt += "   " + m.Log.Split('\n')[0].Trim();
                    var b = Put(w, B(T(txt, 13, muted), () => LogHabit(h, dt, () => EditHabit(h, after)), null, null, M(0, 6, 0, 6)));
                    b.HorizontalContentAlignment = HorizontalAlignment.Left;
                }
            }

            Action save = () =>
            {
                if (title.Text.Trim().Length == 0)
                {
                    Toast("请填写习惯名称");
                    return;
                }

                int n = 1, step = 1;
                int fi = freq.SelectedIndex;
                if (unit.SelectedIndex != 0 && !Number(target, 1, 1000000, out n))
                    return;
                if (fi == 4 && !Number(every, 1, 3650, out step))
                    return;
                if (fi == 3 && mask == 0)
                {
                    Toast("请至少选择一个星期");
                    return;
                }

                if (!begin.SelectedDate.HasValue || end.SelectedDate < begin.SelectedDate)
                {
                    Toast("请检查开始和结束日期");
                    return;
                }

                string time = alarm.Text.Trim();
                TimeSpan ts;
                if (time != "")
                {
                    if (!Utils.ParseClock(time, out ts))
                    {
                        Toast("请填写有效时间，例如 09:00");
                        return;
                    }

                    time = ts.ToString(@"hh\:mm");
                }

                if (time != h.Alarm)
                    h.Sent = "";
                h.Title = title.Text.Trim();
                h.Unit = unit.SelectedIndex;
                h.Target = n;
                h.Interval = step;
                h.Group = group.Text.Trim();
                h.Ask = log.IsChecked == true;
                h.WeekMask = fi == 3 ? mask : fi == 1 ? 62 : fi == 2 ? 65 : 127;
                h.Start = begin.SelectedDate.Value;
                h.End = end.SelectedDate;
                h.Alarm = time;
                if (create)
                {
                    data.Habits.Add(h);
                    archivedView = false;
                    habitFilter = "";
                    habitDate = today;
                }

                if (data.Timer.Link == h.Id)
                    data.Timer.Title = h.Title;
                Commit("习惯已保存", after);
            };
            Action archive = () =>
            {
                h.Archived = h.Archived.HasValue ? null : (DateTime? )today;
                archivedView = false;
                Commit(h.Archived.HasValue ? "习惯已归档，历史打卡仍保留" : "习惯已恢复", after);
            };
            if (!create && h.Archived.HasValue)
                Put(w, B("删除习惯及打卡记录", () =>
                {
                    if (Ask("永久删除此习惯的所有打卡记录？专注记录仍然保留。"))
                    {
                        data.Habits.Remove(h);
                        archivedView = false;
                        Commit();
                    }
                }, null, red));
            Buttons(foot, save, "保存", create ? null : archive, h.Archived.HasValue ? "恢复习惯" : "归档习惯");
            dirty = () => title.Text != h.Title || group.Text != h.Group || target.Text != h.Target.ToString() || alarm.Text != h.Alarm || begin.SelectedDate != h.Start || end.SelectedDate != h.End || mask != h.WeekMask;
        }
    }
}
