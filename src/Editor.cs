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
        void EditEntry(Entry current, int kind, DateTime? when, Action after = null, string parent = "", int rank = 0, string group = "", string preset = "")
        {
            bool fresh = current == null;
            var e = current ?? new Entry
            {
                Type = kind,
                From = when,
                Rank = rank,
                Folder = group,
                Parent = parent,
                Title = preset
            };
            Grid foot;
            var w = Pane(fresh ? "新建" + types[kind] : types[kind] + "详情", out foot, after, 455);
            var title = Input(e.Title, 44, 17);
            title.FontWeight = FontWeights.SemiBold;
            var type = Combo(fresh || kind == 3 ? types : types.Take(3).ToArray(), kind);
            var titleBlock = Hint(title, kind == 3 ? "计划名称" : "写下标题");
            if (kind == 3)
                Put(w, titleBlock, 0, 0, M(0, 0, 0, 14));
            else
            {
                var a = Put(w, G("* 10 98"), 0, 0, M(0, 0, 0, 14));
                Put(a, titleBlock);
                type.Height = 44;
                Put(a, type, 2);
            }

            if (e.Parent != "" || e.Done)
                type.IsEnabled = false;
            var memo = Memo(e.Body, kind == 3 ? 135 : 102);
            Put(w, Hint(memo, "详细说明或笔记"), 0, 0, M(0, 0, 0, 15));
            var begin = DateInput(e.From);
            var finish = DateInput(e.To);
            var clearDate = Icon("close", () =>
            {
                begin.SelectedDate = null;
                finish.SelectedDate = null;
            }, "取消日期", weak, 14);
            var dd = G("* a");
            Put(dd, begin);
            Put(dd, clearDate, 1);
            Put(w, Pair(Field("开始日期", dd), Field("结束日期  ·  跨天可填", finish)));
            var clock = Input(e.At);
            int[] mins =
            {
                -1,
                0,
                5,
                10,
                15,
                30,
                60,
                1440
            };
            var alarm = Combo(new[] { "不提醒", "准时提醒", "提前 5 分钟", "提前 10 分钟", "提前 15 分钟", "提前 30 分钟", "提前 1 小时", "提前 1 天" }, Array.IndexOf(mins, e.Advance));
            Put(w, Pair(Field("时间  ·  可选", Hint(clock, "例如 20:00")), Field("提醒", alarm)));
            var folderNames = new List<string>
            {
                ""
            };
            folderNames.AddRange(data.Folders);
            var f = Combo(folderNames.Select(x => x == "" ? "无清单" : x), folderNames.IndexOf(e.Folder));
            var q = Combo(ranksText, e.Rank);
            var parents = data.Live().Where(x => x.Type == 3 && (!x.Done || x.Id == e.Parent)).ToList();
            var par = Combo(new[] { "不属于计划" }.Concat(parents.Select(x => x.Title)), parents.FindIndex(x => x.Id == e.Parent) + 1);
            Put(w, Pair(Field("所属清单", f), Field("四象限", q)));
            var parentBlock = Put(w, Field("所属计划", par));
            Action adjust = () =>
            {
                q.IsEnabled = type.SelectedIndex == 0 || type.SelectedIndex == 3;
                parentBlock.Visibility = type.SelectedIndex == 0 && parents.Any() ? Visibility.Visible : Visibility.Collapsed;
            };
            type.SelectionChanged += delegate
            {
                adjust();
            };
            adjust();
            var done = Check("已完成", e.Done);
            if (!fresh && e.IsTask)
            {
                Put(w, done);
                type.SelectionChanged += delegate
                {
                    done.Visibility = type.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
                };
            }

            var children = new List<string>();
            var adds = new StackPanel();
            var sub = Input();
            if (kind == 3 || fresh && parent == "")
            {
                var subPanel = Put(w, new StackPanel());
                Action visibility = () => subPanel.Visibility = type.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
                visibility();
                type.SelectionChanged += delegate
                {
                    visibility();
                };
                Section(subPanel, "子任务");
                var sg = Put(subPanel, G("* a"));
                Put(sg, Hint(sub, "输入子任务，按 Enter 添加"));
                Action mark = () =>
                {
                    if (sub.Text.Trim() == "")
                        return;
                    children.Add(sub.Text.Trim());
                    Put(adds, T("·  " + sub.Text.Trim(), 14, muted), 0, 0, M(3, 7, 0, 0));
                    sub.Clear();
                    sub.Focus();
                };
                Put(sg, Icon("plus", mark, "添加子任务", blue), 1);
                Enter(sub, mark);
                Put(subPanel, adds);
            }

            Func<bool> apply = () =>
            {
                if (String.IsNullOrWhiteSpace(title.Text))
                {
                    Toast("请先填写标题");
                    title.Focus();
                    return false;
                }

                var start = begin.SelectedDate;
                var end = finish.SelectedDate;
                if (end.HasValue && !start.HasValue)
                    start = end;
                if (end < start)
                {
                    Toast("结束日期不能早于开始日期");
                    return false;
                }

                string at = clock.Text.Trim();
                TimeSpan t;
                if (at != "")
                {
                    if (!start.HasValue || !Utils.ParseClock(at, out t))
                    {
                        Toast("请同时设置日期和有效的时间，例如 20:00");
                        return false;
                    }

                    at = t.ToString(@"hh\:mm");
                }

                if (alarm.SelectedIndex > 0 && at == "")
                {
                    Toast("设置提醒需要填写具体时间");
                    clock.Focus();
                    return false;
                }

                if (e.At != at || e.From != start || e.Advance != mins[alarm.SelectedIndex])
                    e.Sent = "";
                e.Type = type.SelectedIndex;
                e.Title = title.Text.Trim();
                e.Body = memo.Text.TrimEnd();
                e.From = start;
                e.To = end == start ? null : end;
                e.At = at;
                e.Advance = mins[alarm.SelectedIndex];
                e.Folder = folderNames[f.SelectedIndex];
                e.Rank = e.IsTask ? q.SelectedIndex : 0;
                if (e.Type == 0 && par.SelectedIndex > 0)
                    e.Parent = parents[par.SelectedIndex - 1].Id;
                else if (e.Parent == "" || data.Live().Any(x => x.Id == e.Parent))
                    e.Parent = "";
                if (done.IsChecked == true && e.IsTask)
                    e.Finished = e.Finished ?? DateTime.Now;
                else
                    e.Finished = null;
                if (fresh)
                    data.Entries.Insert(0, e);
                if (data.Timer.Link == e.Id)
                    data.Timer.Title = e.Title;
                if (e.Type == 3)
                {
                    if (sub.Text.Trim() != "")
                        children.Add(sub.Text.Trim());
                    foreach (var text in children)
                        data.Entries.Add(new Entry { Title = text, Folder = e.Folder, Parent = e.Id, Rank = e.Rank });
                    children.Clear();
                    adds.Children.Clear();
                    sub.Clear();
                }

                return true;
            };
            Action save = () =>
            {
                if (apply())
                    Commit(fresh ? "已添加" + types[e.Type] : "已保存", after);
            };
            if (!fresh && kind == 3)
            {
                foreach (var k in data.Kids(e.Id).ToList())
                {
                    var child = k;
                    var row = Put(w, G("a * a"), 0, 0, M(0, 6));
                    Action open = () =>
                    {
                        if (apply())
                        {
                            Save();
                            RefreshPage();
                            EditEntry(child, 0, child.From, () => EditEntry(e, 3, e.From, after));
                        }
                    };
                    var ck = Check("", child.Done);
                    ck.Click += delegate
                    {
                        child.Finished = ck.IsChecked == true ? (DateTime? )DateTime.Now : null;
                        RefreshSaved();
                    };
                    Put(row, ck);
                    var label = Put(row, B(T(child.Title), open, null, null, M(0, 5, 0, 5)), 1);
                    label.HorizontalContentAlignment = HorizontalAlignment.Left;
                    Put(row, Icon("right", open, "编辑子任务"), 2);
                }
            }

            if (!fresh && e.IsTask)
            {
                int secs = data.Records.Where(r => r.Link == e.Id).Sum(r => r.Seconds);
                var line = Put(w, Row(), 0, 0, M(0, 14));
                Put(line, ActionButton("开始专注", () =>
                {
                    if (apply())
                    {
                        Save();
                        ClearPane();
                        LinkClock(e.Id, e.Title);
                    }
                }, "timer"));
                if (secs > 0)
                    Put(line, T("累计 " + Utils.Length(secs), 13, muted), 0, 0, M(14));
            }

            Action del = () =>
            {
                if (e.Type == 3 && data.Kids(e.Id).Any() && !Ask("计划将移入回收站，子任务仍然保留。继续吗？"))
                    return;
                e.Deleted = DateTime.Now;
                Commit("已移至回收站", after);
            };
            Buttons(foot, save, fresh ? "添加" : "保存", fresh ? null : del);
            dirty = () => title.Text != e.Title || memo.Text.Replace("\r\n", "\n") != e.Body.Replace("\r\n", "\n") || sub.Text.Length > 0 || children.Count > 0 || begin.SelectedDate != e.From || finish.SelectedDate != e.To || clock.Text != e.At || q.SelectedIndex != e.Rank || type.SelectedIndex != e.Type || done.IsChecked != e.Done || folderNames[f.SelectedIndex] != e.Folder || mins[alarm.SelectedIndex] != e.Advance;
            if (fresh)
            {
                LaterFocus(title);
                Enter(title, save);
            }
        }

        void Quadrants()
        {
            var g = Put(host, G("*", "a *"), 0, 0, M(28, 25, 28, 22));
            var tasks = data.Live().Where(t => t.IsTask && !t.Done).ToList();
            int count = tasks.Count(t => t.Rank == 0);
            Put(g, Head("四象限", "拖动任务即可调整优先级", ActionButton("未分配  " + count, Unsorted, "inbox"), ActionButton("新建任务", () => EditEntry(null, 0, null), "plus", true)));
            var qg = Put(g, G("* 16 *", "* 16 *"), 0, 1, M(0, 22));
            for (int j = 0; j < 4; j++)
            {
                int n = j + 1;
                string color = ranks[n];
                var subset = tasks.Where(x => x.Rank == n).OrderBy(x => x.Last ?? DateTime.MaxValue).ToList();
                var paneGrid = G("*", "a *");
                var block = Put(qg, Box(paneGrid, paper, 11, M(14, 12, 12, 10), line), j % 2 * 2, j / 2 * 2);
                var h = Put(paneGrid, G("a * a a"), 0, 0, M(4, 0, 0, 6));
                var roman = T(new[] { "Ⅰ", "Ⅱ", "Ⅲ", "Ⅳ" }[j], 13, color, true);
                roman.HorizontalAlignment = HorizontalAlignment.Center;
                var sym = Put(h, Box(roman, new[] { softRed, softOrange, tint, softGreen }[j], 7));
                sym.Height = sym.Width = 27;
                Put(h, T(ranksText[n], 16, color, true), 1, 0, M(9));
                Put(h, T(subset.Count.ToString(), 13, weak), 2, 0, M(3, 0, 7));
                Put(h, Icon("plus", () => EditEntry(null, 0, null, null, "", n), "添加到此象限", color), 3);
                var rows = new StackPanel();
                Put(paneGrid, Scroll(rows), 0, 1);
                if (subset.Count == 0)
                {
                    var emp = Put(paneGrid, B("＋   添加任务", () => EditEntry(null, 0, null, null, "", n), null, weak), 0, 1);
                    emp.HorizontalAlignment = HorizontalAlignment.Center;
                    emp.VerticalAlignment = VerticalAlignment.Center;
                }

                foreach (var e in subset)
                {
                    var row = Put(rows, EntryRow(e, null, true));
                    Point from = new Point();
                    bool pressed = false;
                    row.PreviewMouseLeftButtonDown += (s, ev) =>
                    {
                        from = ev.GetPosition(this);
                        pressed = true;
                    };
                    row.PreviewMouseLeftButtonUp += delegate
                    {
                        pressed = false;
                    };
                    row.PreviewMouseMove += (s, ev) =>
                    {
                        if (!pressed || ev.LeftButton != MouseButtonState.Pressed || (ev.GetPosition(this) - from).Length < 8)
                            return;
                        pressed = false;
                        Mouse.Capture(null);
                        DragDrop.DoDragDrop(row, new DataObject("RiXu.Entry", e.Id), DragDropEffects.Move);
                    };
                }

                block.AllowDrop = true;
                block.DragOver += (s, ev) =>
                {
                    ev.Effects = ev.Data.GetDataPresent("RiXu.Entry") ? DragDropEffects.Move : DragDropEffects.None;
                    if (ev.Effects == DragDropEffects.Move)
                        block.BorderBrush = C(color);
                    ev.Handled = true;
                };
                block.DragLeave += delegate
                {
                    block.BorderBrush = C(line);
                };
                block.Drop += (s, ev) =>
                {
                    string id = ev.Data.GetData("RiXu.Entry") as string;
                    var item = tasks.FirstOrDefault(x => x.Id == id);
                    if (item != null)
                    {
                        item.Rank = n;
                        RefreshSaved();
                    }

                    ev.Handled = true;
                };
            }
        }

        void Unsorted()
        {
            Grid foot;
            var w = Pane("未分配的任务", out foot);
            var a = data.Live().Where(x => x.IsTask && !x.Done && x.Rank == 0).ToList();
            if (!a.Any())
                Empty(w, "ok", "已全部分配");
            foreach (var e in a)
            {
                Put(w, T(e.Title, 15, ink, true), 0, 0, M(0, 12, 0, 6));
                var panel = Put(w, new WrapPanel());
                for (int j = 1; j <= 4; j++)
                {
                    int n = j;
                    var b = B(ranksText[j], () =>
                    {
                        e.Rank = n;
                        RefreshSaved();
                        Unsorted();
                    }, new[] { softRed, softOrange, tint, softGreen }[j - 1], ranks[j], M(8, 6, 8, 6));
                    b.FontSize = 12;
                    Put(panel, b, 0, 0, M(0, 0, 6, 6));
                }

                Put(w, Rule(), 0, 0, M(0, 8));
            }

            Put(foot, ActionButton("完成", ClearPane, null, true), 2);
        }
    }
}
