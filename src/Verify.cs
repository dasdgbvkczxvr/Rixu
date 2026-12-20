// SPDX-License-Identifier: GPL-3.0-only
#if QA
using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.IO;

namespace Rixu
{
    public static class Verify
    {
        public static string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "samples");
        static List<string> report = new List<string>();
        public static void Assert(bool ok, string name)
        {
            if (!ok)
                throw new Exception("FAILED: " + name);
            report.Add("OK  " + name);
        }

        public static int Check(string[] args)
        {
            int exit = 0;
            try
            {
                Directory.CreateDirectory(Folder);
                Disk.Root = Path.Combine(Folder, Guid.NewGuid().ToString("N").Substring(0, 10));
                var db = Data.Initial();
                db.Theme = 1;
                db.Sound = false;
                var day = new DateTime(2026, 12, 20);
                var t = new Entry
                {
                    Title = "跨月",
                    From = day,
                    To = day.AddDays(15),
                    At = "20:30",
                    Advance = 15
                };
                Assert(t.On(day) && t.On(day.AddDays(15)) && !t.On(day.AddDays(16)) && t.Alert() == day.AddHours(20.25), "Span incl. endpoints and advance alert");
                t.Move(day.AddDays(2));
                Assert(t.Last == day.AddDays(17), "Preserve range on move");
                t.Finished = DateTime.Now;
                Assert(!t.Alert().HasValue, "Do not remind completed");
                TimeSpan test;
                Assert(!Utils.ParseClock("26:61", out test) && Utils.ParseClock("9:30", out test), "Clock parsing");
                var h = new Habit
                {
                    Start = day,
                    End = day.AddDays(6),
                    WeekMask = 62,
                    Unit = 2,
                    Target = 2
                };
                db.Habits.Add(h);
                Assert(!h.Due(day) && h.Due(day.AddDays(1)) && !h.Due(day.AddDays(8)), "Weekdays and end date");
                h.WeekMask = 127;
                h.Interval = 3;
                Assert(h.Due(day.AddDays(6)) && !h.Due(day.AddDays(1)), "Interval");
                var af = db.Festivals.First(f => f.Rule == 1);
                Assert(af.When(2026) == new DateTime(2026, 11, 26) && af.When(2027) == new DateTime(2027, 11, 25), "Thanksgiving per year");
                Assert(Festival.Easter(2026) == new DateTime(2026, 4, 5) && Festival.Easter(2027) == new DateTime(2027, 3, 28), "Easter dates");
                Assert(db.Festivals.First(f => f.Rule == 3).When(2026) == new DateTime(2026, 8, 26), "Last Wednesday August");
                Assert(new Festival("", "", 12, 31, 0, 3).On(new DateTime(2027, 1, 2)), "Festival over New Year");
                Assert(!new Festival("", "", 2, 29).When(2027).HasValue, "Leap days");
                Assert(db.Festivals.Count == 20 && db.Festivals.First(f => f.Rule == 6).When(2027) == new DateTime(2027, 6, 25), "Festival catalogue and Midsummer Eve");
                Assert(Enumerable.Range(2000, 101).All(y => db.Festivals.All(f => f.When(y).HasValue)), "All built-in yearly dates 2000-2100");
                var c = db.Timer;
                c.Link = h.Id;
                c.Title = "英语";
                h.Title = "学习";
                c.Limit = 180;
                var start = day.AddDays(1).AddSeconds(-60).ToUniversalTime();
                c.SinceUtc = start;
                c.Pause(start.AddSeconds(30));
                Assert(c.Accumulated == 30 && !c.Running && c.Read(start.AddHours(2)) == 30, "Pause");
                c.SinceUtc = start.AddSeconds(30);
                Disk.Write(db, Disk.FileName, true);
                db = Disk.Read(Disk.FileName);
                h = db.Habits.First();
                Assert(db.Timer.SinceUtc == start.AddSeconds(30) && db.Timer.SinceUtc.Value.Kind == DateTimeKind.Utc, "Recover running clock from disk");
                db.Stop(start.AddMinutes(12), true);
                Assert(db.Records.Count == 2 && db.Seconds(h.Id, day) == 60 && db.Seconds(h.Id, day.AddDays(1)) == 120 && db.RoundCount == 1 && db.Timer.Mode == 2, "Split sessions at midnight, cap countdown");
                Assert(db.Complete(h, day.AddDays(1)) && !db.Complete(h, day), "Habit credit");
                db.SetValue(h, day.AddDays(1), 0);
                Assert(!db.Complete(h, day.AddDays(1)) && db.Seconds(h.Id, day.AddDays(1)) == 120, "Undo mark without removing timer record");
                db.Entries.Add(t);
                t.Body = "<xml> &\n多行编辑";
                Disk.Write(db, Disk.FileName, true);
                Assert(Disk.Read(Disk.FileName).Entries[0].Body == t.Body && Disk.Read(Disk.FileName + ".bak").Entries.Count == 0, "Save, XML escaping, backup");
                db.ResetClock(0);
                db.RoundCount = 3;
                db.Timer.SinceUtc = start;
                db.Stop(start.AddMinutes(25), true);
                Verify.Assert(db.Timer.Mode == 3, "Fourth session leads to long break");
                int cnt = db.Records.Count;
                db.Timer.SinceUtc = start;
                db.Stop(start.AddHours(1), true);
                Verify.Assert(db.Records.Count == cnt && db.Timer.Mode == 0, "Rest excluded from focus");
                db = Data.Initial();
                db.Theme = 1;
                db.Sound = false;
                var main = new Main(db, true);
                main.TestPages();
            }
            catch (Exception ex)
            {
                exit = 1;
                report.Add(ex.ToString());
            }

            File.WriteAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "checks.log"), report);
            return exit;
        }
    }

    public partial class Main
    {
        void Frame(string name, int w = 1200, int h = 730)
        {
            root.Width = w;
            root.Height = h;
            root.Measure(new Size(w, h));
            root.Arrange(new Rect(0, 0, w, h));
            root.UpdateLayout();
            Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
            }));
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            if (timerValue != null)
            {
                var pos = timerValue.TranslatePoint(new Point(timerValue.ActualWidth * .5, timerValue.ActualHeight * .5), root);
                int x = (int)pos.X - 54, y = (int)pos.Y - 16;
                var rect = new Int32Rect(x, y, 108, 32);
                var bytes = new byte[108 * 32 * 4];
                bitmap.CopyPixels(rect, bytes, 108 * 4, 0);
                int filled = Enumerable.Range(0, 108 * 32).Count(i => night ? bytes[4 * i + 2] > 150 : bytes[4 * i + 2] < 110);
                Verify.Assert(filled > 150, "Timer digits " + timerValue.Tag + " visible pixels: " + filled);
            }

            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using (var fs = File.Create(Path.Combine(Verify.Folder, name + ".png")))
                png.Save(fs);
            Verify.Assert(host.ActualWidth > 600 && host.ActualHeight > 400, "Layout " + name);
        }

        static IEnumerable<T> Nodes<T>(DependencyObject obj)
            where T : DependencyObject
        {
            if (obj is T)
                yield return (T)obj;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
                foreach (var n in Nodes<T>(VisualTreeHelper.GetChild(obj, i)))
                    yield return n;
        }

        static void Click(Button button)
        {
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        Button Btn(DependencyObject root, string label)
        {
            return Nodes<Button>(root).First(b => (b.Content as string) == label || Nodes<TextBlock>(b).Any(t => t.Text == label));
        }

        public void TestPages()
        {
            Frame("start");
            DateTime day = today;
            var a = new Entry
            {
                Title = "第一支短片",
                Type = 3,
                Folder = "工作任务",
                Body = "整理素材，完成剪辑。",
                Rank = 2
            };
            data.Entries.Add(a);
            data.Entries.Add(new Entry { Title = "录制开头口播", From = day, Rank = 1, Parent = a.Id, Folder = "工作任务", Body = "对照文案，录完后听一遍。" });
            data.Entries.Add(new Entry { Title = "剪辑第一版", From = day, To = day.AddDays(4), Rank = 2, Parent = a.Id, Folder = "工作任务" });
            data.Entries.Add(new Entry { Title = "整理英语学习材料", From = day.AddDays(-1), Rank = 3, Folder = "学习安排" });
            data.Entries.Add(new Entry { Title = "重要直播", From = day, At = "20:00", Type = 1 });
            data.Entries.Add(new Entry { Title = "备份工程文件", From = day.AddDays(1), Rank = 2 });
            data.Entries.Add(new Entry { Title = "整理素材", From = day.AddDays(10), To = day.AddDays(14), Rank = 4 });
            data.Entries.Add(new Entry { Title = "记录几条明天要问的问题", Type = 2, From = day });
            var eng = new Habit
            {
                Title = "学习英语",
                Start = day.AddDays(-5),
                End = day.AddDays(5),
                Target = 120,
                Unit = 2,
                Group = "学习"
            };
            var bike = new Habit
            {
                Title = "出门散步",
                Start = day.AddDays(-14)
            };
            data.Habits.Add(eng);
            data.Habits.Add(bike);
            for (int i = 1; i <= 5; i++)
            {
                if (i != 3)
                    data.SetValue(eng, day.AddDays(-i), 120);
                data.SetValue(bike, day.AddDays(-i), 1);
            }

            data.Records.Add(new Session { Day = day, Start = day.AddHours(11), Title = eng.Title, Seconds = 1500, Link = eng.Id, Round = true });
            data.Records.Add(new Session { Day = day, Start = day.AddHours(12), Title = a.Title, Seconds = 1342 });
            RefreshPage();
            Frame("tasks");
            Click(Btn(host, "计划"));
            Verify.Assert(list == "计划", "Switch to plans");
            RefreshPage();
            Frame("plans");
            EditEntry(a, 3, null);
            Frame("detail");
            ClearPane();
            ShowList("今天");
            Go(1);
            Frame("calendar");
            byWeek = true;
            RefreshPage();
            Frame("week");
            DayPane(day.AddDays(1));
            Frame("day");
            Nodes<TextBox>(shade).First().Text = "一条测试记录";
            Click(Btn(shade, "添加"));
            Verify.Assert(data.Entries.Any(e => e.From == day.AddDays(1) && e.Type == 2 && e.Title == "一条测试记录"), "Write note from day pane");
            ClearPane();
            FestivalList();
            Frame("festivals");
            EditFestival(data.Festivals[4], null, today);
            Frame("festedit");
            ClearPane();
            byWeek = false;
            cursor = new DateTime(2026, 8, 14);
            RefreshPage();
            Frame("compactcal", 920, 536);
            Go(2);
            Frame("quad");
            Unsorted();
            Frame("unsorted");
            ClearPane();
            Go(3);
            Frame("focus");
            ClockSettings();
            Frame("timerprefs");
            ClearPane();
            LinkClock(eng.Id, eng.Title);
            ToggleClock();
            data.Timer.SinceUtc = DateTime.UtcNow.AddMinutes(-9);
            ShowClock();
            Frame("running");
            ToggleClock();
            data.Stop(DateTime.UtcNow, false);
            Verify.Assert(data.Value(eng, day) == 34, "Focus partial credited");
            Go(4);
            Frame("habit");
            Hit(bike, day);
            Verify.Assert(data.Complete(bike, day), "Click habit");
            Hit(bike, day);
            Verify.Assert(!data.Complete(bike, day), "Undo habit");
            EditHabit(eng);
            Frame("habitedit");
            LogHabit(eng, today, null);
            Frame("loghabit");
            ClearPane();
            Settings();
            Frame("settings");
            ClearPane();
            Go(0);
            ShowList("最近 7 天");
            Frame("next");
            OpenSearch();
            Frame("search");
            data.Theme = 2;
            list = "今天";
            Go(0);
            Frame("dark", 980, 565);
            EditEntry(null, 0, today);
            Frame("darkedit", 980, 565);
            ClearPane();
            Go(3);
            Frame("compactfocus", 920, 535);
            Go(4);
            Frame("compacthabit", 920, 535);
            var alarm = new Entry
            {
                Title = "提醒",
                From = today,
                At = DateTime.Now.ToString("HH:mm"),
                Advance = 0
            };
            data.Entries.Add(alarm);
            Pulse();
            Verify.Assert(alarm.Sent != "", "Reminder scan");
            string fired = alarm.Sent;
            lastScan = DateTime.MinValue;
            toastText.Text = "";
            Pulse();
            Verify.Assert(fired == alarm.Sent && toastText.Text == "", "Do not duplicate reminders");
            data.Theme = 1;
            Go(1);
            byWeek = false;
            cursor = today;
            DayPane(today);
            Frame("today");
            ClearPane();
            EditEntry(null, 0, today);
            Frame("taskcreate");
            Nodes<TextBox>(shade).First().Text = "暂未保存";
            Verify.Assert(dirty() != false, "Guard uncommitted edits");
            ClearPane();
        }
    }
}
#endif
