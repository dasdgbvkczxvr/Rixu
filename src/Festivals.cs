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
        static readonly string[] festivalRules =
        {
            "每年固定日期",
            "11 月第四个星期四",
            "10 月第二个星期一",
            "8 月最后一个星期三",
            "西方复活节",
            "狂欢节星期二（复活节前 47 天）",
            "6 月 19 至 25 日之间的星期五",
            "仅这一次"
        };
        void FestivalList()
        {
            Grid foot;
            var p = Pane("文化节日", out foot, null, 470);
            int y = cursor.Year;
            var row = Put(p, G("a * a a"), 0, 0, M(0, 0, 0, 18));
            Put(row, Icon("left", () =>
            {
                if (y > 1901)
                {
                    cursor = cursor.AddYears(-1);
                    RefreshPage();
                    FestivalList();
                }
            }, "上一年"));
            Put(row, T(y + " 年", 16, ink, true), 1, 0, M(7));
            Put(row, Icon("right", () =>
            {
                if (y < 2199)
                {
                    cursor = cursor.AddYears(1);
                    RefreshPage();
                    FestivalList();
                }
            }, "下一年"), 2);
            Put(row, ActionButton("添加节日", () => EditFestival(null, FestivalList, cursor), "plus", true), 3, 0, M(13));
            foreach (var f in data.Festivals.OrderBy(x => x.When(y) ?? DateTime.MaxValue))
            {
                var d = f.When(y);
                var g = Put(p, G("a * a"), 0, 0, M(0, 2, 0, 3));
                var date = T(d.HasValue ? d.Value.ToString("MM.dd") : f.Year > 0 ? f.Year + " 年" : "—", 13, weak);
                date.Width = 59;
                Put(g, date);
                var item = Put(g, B(T(f.Label, 14, f.Hidden ? weak : ink), () => EditFestival(f, FestivalList, cursor), null, null, M(5, 8, 5, 8), "plain", "编辑节日"), 1);
                item.HorizontalContentAlignment = HorizontalAlignment.Left;
                var show = Put(g, B(f.Hidden ? "已隐藏" : "显示中", () =>
                {
                    f.Hidden = !f.Hidden;
                    RefreshSaved();
                    FestivalList();
                }, f.Hidden ? hover : softGreen, f.Hidden ? weak : green, M(8, 4, 8, 4)), 2);
                show.FontSize = 12;
                Put(p, Rule());
            }

            Put(foot, ActionButton("完成", ClearPane), 2);
        }

        void EditFestival(Festival original, Action after, DateTime d)
        {
            Grid foot;
            var p = Pane(original == null ? "添加文化节日" : "编辑文化节日", out foot, after);
            var f = original ?? new Festival("", "", d.Month, d.Day);
            var name = Input(f.Name);
            var region = Input(f.Region);
            var days = Input(f.Days.ToString());
            var rule = Combo(festivalRules, f.Year > 0 ? 7 : f.Rule);
            var date = DateInput(f.When(d.Year) ?? new DateTime(f.Year > 0 ? f.Year : 2000, f.Month, f.Day));
            Put(p, Field("名称", Hint(name, "节日名称")));
            Put(p, Field("国家或地区  ·  可选", region));
            Put(p, Field("日期规则", rule));
            Put(p, Pair(Field("第一天", date), Field("持续天数", days)));
            var enabled = Put(p, Check("显示在日历中", !f.Hidden));
            Action update = () =>
            {
                int i = rule.SelectedIndex;
                date.IsEnabled = i == 0 || i == 7;
                if (!date.IsEnabled)
                    date.SelectedDate = new Festival("", "", 1, 1, i).When(d.Year);
            };
            update();
            rule.SelectionChanged += delegate
            {
                update();
            };
            if (original == null)
                LaterFocus(name);
            Action save = () =>
            {
                if (name.Text.Trim() == "" || !date.SelectedDate.HasValue)
                {
                    Toast("请填写节日名称和日期");
                    return;
                }

                int n;
                if (!Number(days, 1, 31, out n))
                    return;
                f.Name = name.Text.Trim();
                f.Region = region.Text.Trim();
                f.Hidden = enabled.IsChecked != true;
                f.Days = n;
                f.Month = date.SelectedDate.Value.Month;
                f.Day = date.SelectedDate.Value.Day;
                f.Year = rule.SelectedIndex == 7 ? date.SelectedDate.Value.Year : 0;
                f.Rule = rule.SelectedIndex == 7 ? 0 : rule.SelectedIndex;
                if (original == null)
                    data.Festivals.Add(f);
                Commit("已保存节日", after);
            };
            Action remove = () =>
            {
                if (Ask("删除「" + f.Label + "」及其每年的显示记录？"))
                {
                    data.Festivals.Remove(f);
                    Commit("已删除节日", after);
                }
            };
            Buttons(foot, save, "保存", original == null ? null : remove);
        }
    }
}
