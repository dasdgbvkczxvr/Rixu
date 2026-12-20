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
        string list = "今天", folder = "", keyword = "";
        string ListName
        {
            get
            {
                return list == "清单" ? folder : list;
            }
        }

        void ShowList(string name, string group = "")
        {
            list = name;
            folder = group;
            keyword = "";
            page = 0;
            RefreshPage();
        }

        void OpenSearch()
        {
            list = "搜索";
            keyword = "";
            folder = "";
            page = 0;
            Go(0);
        }

        void Tasks()
        {
            var outer = Put(host, G("201 *"));
            var side = G("*", "a * a");
            Put(outer, Box(side, pane, 0, M(12, 0, 12, 0)));
            var top = Put(side, new StackPanel(), 0, 0, M(0, 27));
            var fs = Put(side, new StackPanel(), 0, 1);
            Grid.SetRow(fs, 1);
            side.Children.Remove(fs);
            Put(side, Scroll(fs), 0, 1);
            var low = Put(side, new StackPanel(), 0, 2, M(0, 6, 0, 15));
            Func<StackPanel, string, string, int, bool, Button> nb = (panel, key, label, num, selected) =>
            {
                var row = G("28 * a");
                Put(row, I(key, selected ? blue : muted, 18));
                Put(row, T(label, 14, selected ? blue : ink, selected), 1);
                if (num > 0)
                    Put(row, T(num.ToString(), 12, selected ? blue : weak), 2, 0, M(4));
                var b = B(row, null, selected ? tint : null, null, M(10, 8, 10, 8), selected ? "fill" : "plain");
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                b.MinHeight = 40;
                return Put(panel, b, 0, 0, M(0, 1, 0, 1));
            };
            var active = data.Live().Where(x => !x.Done).ToList();
            var items = active.Where(x => x.IsTask).ToList();
            Action<StackPanel, string, string, int> nav = (s, k, name, n) => nb(s, k, name, n, list == name).Click += delegate
            {
                ShowList(name);
            };
            nav(top, "sun", "今天", items.Count(e => e.On(today)) + data.Habits.Count(h => h.Due(today) && !data.Complete(h, today)));
            nav(top, "cal", "最近 7 天", items.Count(x => x.From <= today.AddDays(6) && x.Last >= today));
            nav(top, "inbox", "收集箱", active.Count(x => !x.From.HasValue && x.Folder == "" && x.Parent == "" && x.Type != 3));
            nav(top, "plan", "计划", items.Count(x => x.Type == 3));
            nav(top, "all", "全部", items.Count);
            Put(top, Rule(), 0, 0, M(9, 14, 9, 10));
            var bar = Put(top, G("* a"), 0, 0, M(10, 0, 4, 4));
            Put(bar, T("清单", 12, weak, true));
            Put(bar, Icon("plus", () => EditFolder(null), "新建清单", weak, 17), 1);
            foreach (var f in data.Folders)
            {
                string name = f;
                var b = nb(fs, "folder", name, items.Count(x => x.Folder == name), list == "清单" && name == folder);
                b.Click += delegate
                {
                    ShowList("清单", name);
                };
                b.ToolTip = name;
            }

            nav(low, "ok", "已完成", 0);
            nav(low, "trash", "回收站", data.Entries.Count(e => e.Deleted.HasValue));
            var main = Put(outer, G("*", "a a *"), 1, 0, M(31, 26, 30, 10));
            string sub = list == "今天" ? today.ToString("yyyy年M月d日") + "  ·  " + Utils.Day(today) : list == "最近 7 天" ? today.ToString("M月d日") + " 至 " + today.AddDays(6).ToString("M月d日") : list == "收集箱" ? "暂未安排日期和清单的记录" : list == "计划" ? "长期项目与子任务" : list == "回收站" ? "可在此恢复已删除的记录" : "";
            bool extra = list != "已完成" && list != "回收站" && list != "搜索";
            var head = Head(ListName, sub, list == "清单" ? Icon("edit", () => EditFolder(folder), "编辑清单") : null, list == "今天" ? ActionButton("安排明天", () => DayPane(today.AddDays(1)), "cal") : null, extra ? ActionButton(list == "计划" ? "新建计划" : "新建", () => EditEntry(null, list == "计划" ? 3 : 0, ChosenDate(), null, "", 0, folder), "plus", true) : null);
            Put(main, head);
            var body = new StackPanel
            {
                Margin = M(0, 0, 4, 10)
            };
            Put(main, Scroll(body), 0, 2);
            if (extra || list == "搜索")
            {
                var g = Put(main, G("* a"), 0, 1, M(0, 19, 3, 4));
                var entry = Input("", 43, 15);
                entry.Padding = M(39, 5, 12, 5);
                entry.Background = C(pane);
                bool search = list == "搜索";
                var holder = Hint(entry, search ? "搜索标题、详情、计划和清单" : list == "计划" ? "写下计划名称，按 Enter 新建" : "添加任务，按 Enter 保存", 41);
                Put(g, holder);
                var icon = Put(holder, I(search ? "search" : "plus", search ? muted : blue, 19), 0, 0, M(13));
                icon.HorizontalAlignment = HorizontalAlignment.Left;
                icon.IsHitTestVisible = false;
                if (search)
                {
                    entry.Text = keyword;
                    entry.TextChanged += delegate
                    {
                        keyword = entry.Text.Trim();
                        body.Children.Clear();
                        FillTasks(body);
                    };
                    Put(g, B("返回今天", () => ShowList("今天"), null, blue), 1, 0, M(8));
                    LaterFocus(entry);
                }
                else
                {
                    Action submit = () =>
                    {
                        if (entry.Text.Trim() == "")
                        {
                            entry.Focus();
                            return;
                        }

                        data.Entries.Insert(0, new Entry { Title = entry.Text.Trim(), From = ChosenDate(), Folder = folder, Type = list == "计划" ? 3 : 0 });
                        RefreshSaved();
                    };
                    Enter(entry, submit);
                    var add = Put(holder, Icon("move", submit, "保存", blue, 17), 0, 0, M(0, 0, 6));
                    add.HorizontalAlignment = HorizontalAlignment.Right;
                    add.Visibility = Visibility.Collapsed;
                    entry.TextChanged += delegate
                    {
                        add.Visibility = entry.Text.Trim().Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                        entry.Padding = M(39, 5, 40, 5);
                    };
                }
            }

            FillTasks(body);
        }

        DateTime? ChosenDate()
        {
            return list == "今天" || list == "最近 7 天" ? (DateTime? )today : null;
        }

        void FillTasks(StackPanel body)
        {
            var live = data.Live().ToList();
            if (list == "今天")
            {
                var due = live.Where(e => e.On(today)).ToList();
                var habits = data.Habits.Where(h => h.Due(today)).ToList();
                var past = live.Where(t => t.IsTask && !t.Done && t.Last < today).OrderByDescending(t => t.Last).ToList();
                var fests = data.Festivals.Where(f => f.On(today)).ToList();
                if (fests.Any())
                {
                    var r = Put(body, Row(), 0, 0, M(0, 13, 0, 0));
                    Put(r, I("star", orange, 15));
                    Put(r, T(String.Join("    ", fests.Select(f => f.Label)), 13, orange), 0, 0, M(6));
                }

                var tasks = due.Where(e => e.IsTask && !e.Done).OrderBy(e => e.Rank == 0 ? 5 : e.Rank).ToList();
                Section(body, "今日任务", tasks.Count);
                foreach (var e in tasks)
                    Put(body, EntryRow(e));
                if (tasks.Count == 0)
                {
                    if (due.Count == 0 && habits.Count == 0 && past.Count == 0)
                    {
                        Empty(body, "tasks", "今天还没有任务", "在上方直接输入，或从日历安排一天", 33);
                        var a = Put(body, Row(), 0, 0, M(0, 0, 0, 16));
                        a.HorizontalAlignment = HorizontalAlignment.Center;
                        Put(a, ActionButton("写备注", () => EditEntry(null, 2, today), "note"));
                        Put(a, ActionButton("记事件", () => EditEntry(null, 1, today), "clock"), 0, 0, M(10));
                        Put(a, ActionButton("添加习惯", () => EditHabit(null), "habit"), 0, 0, M(10));
                    }
                    else
                        Put(body, T(due.Any(e => e.Done) ? "今天的任务已全部完成" : "今天还没有安排任务", 14, weak), 0, 0, M(2, 6, 0, 9));
                }

                if (habits.Any())
                {
                    Section(body, "今日习惯", habits.Count(h => !data.Complete(h, today)));
                    foreach (var h in habits.OrderBy(x => data.Complete(x, today)))
                        Put(body, HabitLine(h, today));
                }

                GroupEntries(body, "今日事件", due.Where(e => e.Type == 1));
                GroupEntries(body, "今日备注", due.Where(e => e.Type == 2));
                if (past.Any())
                    GroupEntries(body, "之前未完成", past);
                GroupEntries(body, "已完成", due.Where(e => e.Done));
                var next = live.Where(e => !e.Done && e.From == today.AddDays(1)).ToList();
                if (next.Any())
                    GroupEntries(body, "明天", next);
                return;
            }

            if (list == "最近 7 天")
            {
                for (int i = 0; i < 7; i++)
                {
                    var d = today.AddDays(i);
                    var arr = live.Where(e => e.On(d) && !e.Done).ToList();
                    var hlist = data.Habits.Where(h => h.Due(d)).ToList();
                    var header = G("* a");
                    Put(header, T((i == 0 ? "今天    " : i == 1 ? "明天    " : "") + Utils.Date(d) + "   " + Utils.Day(d), 14, i == 0 ? blue : ink, true));
                    Put(header, Icon("plus", () => EditEntry(null, 0, d), "添加任务"), 1);
                    Put(body, header, 0, 0, M(0, 14, 0, 4));
                    foreach (var e in arr.OrderBy(e => e.At))
                        Put(body, EntryRow(e));
                    foreach (var h in hlist)
                        Put(body, HabitLine(h, d));
                    if (arr.Count + hlist.Count == 0)
                        Put(body, T("暂无安排", 13, weak), 0, 0, M(2, 3, 0, 8));
                }

                return;
            }

            IEnumerable<Entry> rows = live;
            if (list == "搜索")
            {
                if (keyword == "")
                {
                    Empty(body, "search", "输入关键词查找记录");
                    return;
                }

                rows = live.Where(e => (e.Title + "\n" + e.Body + "\n" + e.Folder).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            else if (list == "回收站")
                rows = data.Entries.Where(e => e.Deleted.HasValue).OrderByDescending(e => e.Deleted);
            else if (list == "已完成")
                rows = live.Where(e => e.Done).OrderByDescending(e => e.Finished);
            else if (list == "计划")
                rows = live.Where(e => e.Type == 3 && !e.Done);
            else if (list == "收集箱")
                rows = live.Where(e => e.From == null && e.Folder == "" && e.Parent == "" && e.Type != 3 && !e.Done);
            else
                rows = live.Where(e => !e.Done && (list != "清单" || e.Folder == folder));
            var found = rows.ToList();
            if (found.Count == 0)
            {
                Empty(body, list == "计划" ? "plan" : list == "回收站" ? "trash" : list == "搜索" ? "search" : "inbox", list == "计划" ? "还没有计划" : list == "搜索" ? "没有找到匹配的记录" : "这里还没有记录", list == "计划" ? "新建一个长期项目，再添加可以逐项完成的子任务" : "");
                return;
            }

            Put(body, Rule(), 0, 0, M(0, 16));
            foreach (var e in found)
                Put(body, EntryRow(e));
        }

        void GroupEntries(Panel p, string title, IEnumerable<Entry> items)
        {
            var a = items.ToList();
            if (a.Count == 0)
                return;
            Section(p, title, a.Count);
            foreach (var e in a.OrderBy(x => x.At))
                Put(p, EntryRow(e));
        }

        Button TickBox(bool done, string color, Action click, bool round = false)
        {
            var mark = Box(done ? I("check", "#FFFFFF", 14) : null, done ? solid : paper, round ? 11 : 5, null, done ? solid : color);
            mark.BorderThickness = new Thickness(1.5);
            mark.Height = mark.Width = 19;
            return B(mark, click, null, null, new Thickness(5), "plain", done ? "撤销完成" : "标记完成");
        }

        void ToggleEntry(Entry e, Action after = null)
        {
            if (!e.Done && e.Type == 3 && data.Kids(e.Id).Any(x => !x.Done) && !Ask("仍有子任务未完成。仅完成计划，保留这些子任务？"))
                return;
            e.Finished = e.Done ? (DateTime? )null : DateTime.Now;
            RefreshSaved();
            if (after != null)
                after();
        }

        FrameworkElement EntryRow(Entry e, Action after = null, bool small = false)
        {
            var g = G("a * a a");
            g.MinHeight = small ? 45 : 51;
            bool removed = e.Deleted.HasValue;
            if (e.IsTask && !removed)
                Put(g, TickBox(e.Done, e.Rank > 0 ? ranks[e.Rank] : weak, () => ToggleEntry(e, after)), 0, 0, M(0, 0, 3));
            else
                Put(g, I(removed ? "trash" : e.Type == 1 ? "clock" : "note", removed ? weak : e.Type == 1 ? purple : green, 18), 0, 0, M(6, 0, 9));
            Action edit = () =>
            {
                if (!removed)
                    EditEntry(e, e.Type, e.From, after);
            };
            var center = G("* a");
            var s = Put(center, new StackPanel());
            s.VerticalAlignment = VerticalAlignment.Center;
            var t = Put(s, T(e.Title, small ? 14 : 15, e.Done ? weak : ink, e.Type == 3));
            if (e.Done)
                t.TextDecorations = TextDecorations.Strikethrough;
            var meta = new List<string>();
            if (e.Type == 3)
            {
                var a = data.Kids(e.Id).ToList();
                meta.Add("计划  " + a.Count(x => x.Done) + " / " + a.Count);
            }

            if (!String.IsNullOrEmpty(e.Parent))
            {
                var par = data.Live().FirstOrDefault(p => p.Id == e.Parent);
                if (par != null)
                    meta.Add(par.Title);
            }

            if (!small && e.Folder != "" && list != "清单")
                meta.Add(e.Folder);
            if (e.Body != "" && meta.Count == 0)
                meta.Add(e.Body.Split('\n')[0].Trim());
            if (meta.Count > 0)
                Put(s, T(String.Join("  ·  ", meta), 12, weak), 0, 0, M(0, 3));
            string time = e.At;
            if (e.From.HasValue && (!small || e.From.Value != today))
            {
                if (e.To.HasValue && e.To != e.From)
                    time = e.From.Value.ToString("M/d") + "–" + e.To.Value.ToString("M/d") + "  " + time;
                else if (e.From != today || list != "今天")
                    time = Utils.Date(e.From.Value) + "  " + time;
            }

            if (time.Trim() != "")
                Put(center, T(time.Trim(), 12, e.Last < today && !e.Done && e.IsTask ? red : muted), 1, 0, M(5));
            var b = Put(g, B(center, edit, null, null, M(3, 6, 6, 6), "plain", e.Title), 1);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            if (!removed && e.IsTask && !e.Done)
            {
                if (e.Last < today && !small)
                    Put(g, Icon("move", () =>
                    {
                        e.Move(today);
                        RefreshSaved("已移到今天");
                    }, "移到今天", blue, 17), 2);
                Put(g, Icon("timer", () => LinkClock(e.Id, e.Title), "为此任务专注", weak, 17), 3);
            }

            if (removed)
            {
                Put(g, B("恢复", () =>
                {
                    e.Deleted = null;
                    RefreshSaved("已恢复");
                }, null, blue, M(6, 4, 6, 4)), 2);
                Put(g, Icon("trash", () =>
                {
                    if (Ask("永久删除「" + e.Title + "」？此操作无法撤销。"))
                    {
                        data.Entries.Remove(e);
                        foreach (var x in data.Entries.Where(x => x.Parent == e.Id))
                            x.Parent = "";
                        RefreshSaved();
                    }
                }, "永久删除", red), 3);
            }

            var border = Box(g, null, 0);
            border.BorderBrush = C(line);
            border.BorderThickness = M(0, 0, 0, 1);
            return border;
        }

        void EditFolder(string name)
        {
            Grid foot;
            var w = Pane(name == null ? "新建清单" : "编辑清单", out foot);
            var tb = Input(name ?? "");
            Put(w, Field("清单名称", tb));
            LaterFocus(tb);
            Action save = () =>
            {
                string t = tb.Text.Trim();
                if (t.Length == 0 || data.Folders.Any(f => f != name && f == t))
                {
                    Toast("请输入不重复的清单名");
                    return;
                }

                if (name == null)
                    data.Folders.Add(t);
                else
                {
                    data.Folders[data.Folders.IndexOf(name)] = t;
                    foreach (var e in data.Entries.Where(e => e.Folder == name))
                        e.Folder = t;
                }

                list = "清单";
                folder = t;
                Commit();
            };
            Action drop = () =>
            {
                if (Ask("移除清单？清单内的记录会保留。"))
                {
                    foreach (var e in data.Entries.Where(e => e.Folder == name))
                        e.Folder = "";
                    data.Folders.Remove(name);
                    list = "全部";
                    folder = "";
                    Commit();
                }
            };
            Buttons(foot, save, "保存", name != null ? drop : null);
            Enter(tb, save);
        }
    }
}
