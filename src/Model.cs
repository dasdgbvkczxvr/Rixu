// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Globalization;
using System.Text;

namespace Rixu
{
    public class Entry
    {
        public string Id = Guid.NewGuid().ToString("N"), Title = "", Body = "", Folder = "", Parent = "", At = "", Sent = "";
        public int Type, Rank, Advance = -1;
        public DateTime? From, To, Finished, Deleted;
        [XmlIgnore]
        public bool IsTask
        {
            get
            {
                return Type == 0 || Type == 3;
            }
        }

        [XmlIgnore]
        public bool Done
        {
            get
            {
                return Finished.HasValue;
            }
        }

        [XmlIgnore]
        public DateTime? Last
        {
            get
            {
                return To ?? From;
            }
        }

        public bool On(DateTime d)
        {
            return !Deleted.HasValue && From.HasValue && From.Value.Date <= d.Date && Last.Value.Date >= d.Date;
        }

        public void Move(DateTime d)
        {
            int n = From.HasValue ? (Last.Value - From.Value).Days : 0;
            From = d.Date;
            To = n > 0 ? (DateTime? )d.Date.AddDays(n) : null;
            Sent = "";
        }

        public DateTime? Alert()
        {
            TimeSpan time;
            if (Deleted.HasValue || Done || !From.HasValue || Advance < 0 || !Utils.ParseClock(At, out time))
                return null;
            return From.Value.Date.Add(time).AddMinutes(-Advance);
        }
    }

    public class Mark
    {
        public DateTime Day;
        public int Units;
        public string Log = "";
    }

    public class Habit
    {
        public string Id = Guid.NewGuid().ToString("N"), Title = "", Group = "", Alarm = "", Sent = "";
        public DateTime Start = DateTime.Today;
        public DateTime? End, Archived;
        public int WeekMask = 127, Interval = 1, Unit, Target = 1;
        public bool Ask;
        public List<Mark> Marks = new List<Mark>();
        public bool Due(DateTime d)
        {
            d = d.Date;
            return d >= Start.Date && (!End.HasValue || d <= End.Value.Date) && (!Archived.HasValue || d < Archived.Value.Date) && ((d - Start.Date).Days % Math.Max(1, Interval) == 0) && (WeekMask & (1 << (int)d.DayOfWeek)) != 0;
        }

        public Mark Find(DateTime d)
        {
            return Marks.FirstOrDefault(m => m.Day.Date == d.Date);
        }

        public Mark Get(DateTime d)
        {
            var m = Find(d);
            if (m == null)
            {
                m = new Mark
                {
                    Day = d.Date
                };
                Marks.Add(m);
            }

            return m;
        }

        [XmlIgnore]
        public string Suffix
        {
            get
            {
                return Unit == 2 ? "分钟" : Unit == 1 ? "次" : "";
            }
        }

        [XmlIgnore]
        public string Frequency
        {
            get
            {
                if (Interval > 1)
                    return "每 " + Interval + " 天";
                if (WeekMask == 127)
                    return "每天";
                if (WeekMask == 62)
                    return "周一至周五";
                if (WeekMask == 65)
                    return "周末";
                return "每周" + String.Join("、", Enumerable.Range(1, 7).Where(i => (WeekMask & (1 << (i % 7))) != 0).Select(i => "日一二三四五六"[i % 7].ToString()));
            }
        }
    }

    public class Festival
    {
        public string Name = "", Region = "";
        public int Month = 1, Day = 1, Rule, Days = 1, Year;
        public bool Hidden;
        public Festival()
        {
        }

        public Festival(string n, string r, int m, int d, int rule = 0, int days = 1)
        {
            Name = n;
            Region = r;
            Month = m;
            Day = d;
            Rule = rule;
            Days = days;
        }

        public static DateTime Easter(int year)
        {
            int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
            int t = h + l - 7 * m + 114;
            return new DateTime(year, t / 31, t % 31 + 1);
        }

        public DateTime? When(int y)
        {
            if (Year > 0 && y != Year)
                return null;
            if (Rule == 1 || Rule == 2)
            {
                var a = new DateTime(y, Rule == 1 ? 11 : 10, 1);
                return a.AddDays(((Rule == 1 ? 4 : 1) + 7 - (int)a.DayOfWeek) % 7 + (Rule == 1 ? 21 : 7));
            }

            if (Rule == 3)
            {
                var a = new DateTime(y, 8, 31);
                return a.AddDays(-((7 + (int)a.DayOfWeek - 3) % 7));
            }

            if (Rule == 4 || Rule == 5)
                return Easter(y).AddDays(Rule == 4 ? 0 : -47);
            if (Rule == 6)
            {
                var a = new DateTime(y, 6, 19);
                return a.AddDays((12 - (int)a.DayOfWeek) % 7);
            }

            if (Day > DateTime.DaysInMonth(y, Month))
                return null;
            return new DateTime(y, Month, Day);
        }

        public bool On(DateTime d)
        {
            if (Hidden)
                return false;
            var a = When(d.Year);
            if (a.HasValue && d >= a.Value && (d - a.Value).Days < Days)
                return true;
            if (d.DayOfYear >= Days || d.Year <= 1)
                return false;
            a = When(d.Year - 1);
            return a.HasValue && (d - a.Value).Days < Days;
        }

        [XmlIgnore]
        public string Label
        {
            get
            {
                return String.IsNullOrWhiteSpace(Region) ? Name : Name + " · " + Region;
            }
        }

        public static List<Festival> DefaultList()
        {
            return new List<Festival>
            {
                new Festival("新年", "", 1, 1),
                new Festival("三王节", "西班牙", 1, 6),
                new Festival("情人节", "", 2, 14),
                new Festival("狂欢节星期二", "巴西等", 2, 1, 5),
                new Festival("女儿节", "日本", 3, 3),
                new Festival("圣帕特里克节", "爱尔兰", 3, 17),
                new Festival("复活节", "西方", 4, 1, 4),
                new Festival("泼水节", "泰国", 4, 13, 0, 3),
                new Festival("仲夏夜", "瑞典", 6, 19, 6),
                new Festival("太阳节", "秘鲁", 6, 24),
                new Festival("圣费尔明节开幕", "西班牙", 7, 6),
                new Festival("番茄大战", "西班牙", 8, 1, 3),
                new Festival("感恩节", "加拿大", 10, 1, 2),
                new Festival("万圣夜", "", 10, 31),
                new Festival("亡灵节", "墨西哥", 11, 1, 0, 2),
                new Festival("篝火之夜", "英国", 11, 5),
                new Festival("感恩节", "美国", 11, 1, 1),
                new Festival("平安夜", "", 12, 24),
                new Festival("圣诞节", "", 12, 25),
                new Festival("节礼日", "英国等", 12, 26)
            };
        }
    }

    public class Session
    {
        public DateTime Day, Start;
        public int Seconds, Mode;
        public bool Round;
        public string Link = "", Title = "";
    }

    public class Clock
    {
        public int Mode, Limit = 1500, Accumulated;
        public string Link = "", Title = "";
        public DateTime? SinceUtc;
        public List<Session> Parts = new List<Session>();
        [XmlIgnore]
        public bool Running
        {
            get
            {
                return SinceUtc.HasValue;
            }
        }

        [XmlIgnore]
        public bool Active
        {
            get
            {
                return Running || Accumulated > 0;
            }
        }

        public int Read(DateTime utc)
        {
            int dt = SinceUtc.HasValue ? (int)Math.Max(0, Math.Min(86400 * 30, (utc - SinceUtc.Value).TotalSeconds)) : 0;
            return Mode == 1 ? Accumulated + dt : Math.Min(Limit, Accumulated + dt);
        }

        public void Pause(DateTime utc)
        {
            if (!Running)
                return;
            int delta = Read(utc) - Accumulated;
            var cursor = SinceUtc.Value;
            SinceUtc = null;
            if (delta <= 0)
                return;
            Accumulated += delta;
            if (Mode > 1)
                return;
            while (delta > 0)
            {
                var local = cursor.ToLocalTime();
                int n = Math.Min(delta, Math.Max(1, (int)Math.Ceiling((local.Date.AddDays(1).ToUniversalTime() - cursor).TotalSeconds)));
                var s = Parts.FirstOrDefault(p => p.Day == local.Date);
                if (s == null)
                {
                    s = new Session
                    {
                        Day = local.Date,
                        Start = local,
                        Link = Link,
                        Title = Title,
                        Mode = Mode
                    };
                    Parts.Add(s);
                }

                s.Seconds += n;
                cursor = cursor.AddSeconds(n);
                delta -= n;
            }
        }
    }

    public class Data
    {
        public int Version = 1, Theme, Work = 25, Short = 5, Long = 15, RoundCount;
        public bool Tray, Hotkey = true, Sound = true, AutoBreak, ShowHabits = true;
        public List<Entry> Entries = new List<Entry>();
        public List<Habit> Habits = new List<Habit>();
        public List<Session> Records = new List<Session>();
        public List<Festival> Festivals = new List<Festival>();
        public List<string> Folders = new List<string>();
        public Clock Timer = new Clock();
        public static Data Initial()
        {
            return new Data
            {
                Festivals = Festival.DefaultList(),
                Folders = new List<string>
                {
                    "工作任务",
                    "个人备忘",
                    "学习安排"
                }
            };
        }

        public IEnumerable<Entry> Live()
        {
            return Entries.Where(e => !e.Deleted.HasValue);
        }

        public IEnumerable<Entry> Kids(string id)
        {
            return Live().Where(e => e.Parent == id);
        }

        public int Seconds(string id, DateTime d)
        {
            return Records.Where(r => r.Link == id && r.Day.Date == d.Date).Sum(r => r.Seconds);
        }

        public int Value(Habit h, DateTime d)
        {
            var m = h.Find(d);
            return Math.Max(0, (m == null ? 0 : m.Units) + (h.Unit == 2 ? Seconds(h.Id, d) / 60 : 0));
        }

        public void SetValue(Habit h, DateTime d, int value)
        {
            h.Get(d).Units = value - (h.Unit == 2 ? Seconds(h.Id, d) / 60 : 0);
        }

        public bool Complete(Habit h, DateTime d)
        {
            return Value(h, d) >= h.Target;
        }

        public void ResetClock(int mode)
        {
            var old = Timer;
            Timer = new Clock
            {
                Mode = mode,
                Limit = 60 * (mode == 2 ? Short : mode == 3 ? Long : Work),
                Link = old.Link,
                Title = old.Title
            };
        }

        public void Stop(DateTime now, bool finished)
        {
            var c = Timer;
            c.Pause(now);
            bool success = finished && c.Mode == 0 && c.Accumulated == c.Limit;
            if (success && c.Parts.Count > 0)
            {
                c.Parts.Last().Round = true;
                RoundCount++;
            }

            Records.AddRange(c.Parts);
            ResetClock(success ? (RoundCount % 4 == 0 ? 3 : 2) : c.Mode > 1 ? 0 : c.Mode);
        }

        public void Validate()
        {
            if (Version != 1 || Work < 1 || Work > 240 || Short < 1 || Short > 120 || Long < 1 || Long > 120 || Theme < 0 || Theme > 2 || Timer == null || Timer.Mode < 0 || Timer.Mode > 3 || Timer.Limit < 1 || Timer.Accumulated < 0)
                throw new InvalidDataException("不支持此数据版本或计时设置无效。");
            var ids = new HashSet<string>();
            foreach (var e in Entries)
            {
                if (e == null || String.IsNullOrEmpty(e.Id) || !ids.Add(e.Id) || String.IsNullOrWhiteSpace(e.Title) || e.Rank < 0 || e.Rank > 4 || e.Type < 0 || e.Type > 3 || e.To < e.From)
                    throw new InvalidDataException("任务数据无效。");
            }

            foreach (var h in Habits)
                if (h == null || String.IsNullOrEmpty(h.Id) || !ids.Add(h.Id) || h.Target < 1 || h.Unit < 0 || h.Unit > 2 || h.WeekMask < 1 || h.Interval < 1 || h.End < h.Start)
                    throw new InvalidDataException("习惯数据无效。");
            foreach (var f in Festivals)
                if (f == null || f.Month < 1 || f.Month > 12 || f.Year < 0 || f.Year > 2200 || f.Day < 1 || f.Day > DateTime.DaysInMonth(f.Year > 0 ? f.Year : 2000, f.Month) || f.Days < 1 || f.Days > 31 || f.Rule < 0 || f.Rule > 6)
                    throw new InvalidDataException("节日数据无效。");
            if (Records.Concat(Timer.Parts).Any(r => r == null || r.Seconds < 0 || r.Seconds > 172800) || Folders.Any(n => String.IsNullOrWhiteSpace(n)) || Habits.Any(h => h.Marks.Any(m => m == null)))
                throw new InvalidDataException("数据文件缺少必要记录。");
        }
    }

    public static class Disk
    {
        public static string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RiXuPlanner");
        public static string FileName
        {
            get
            {
                return Path.Combine(Root, "rixu.xml");
            }
        }

        static XmlSerializer serializer = new XmlSerializer(typeof(Data));
        public static Data Read(string path)
        {
            using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000000 }))
            {
                var data = (Data)serializer.Deserialize(reader);
                data.Validate();
                return data;
            }
        }

        public static void Write(Data data, string path, bool own)
        {
            data.Validate();
            var dir = Path.GetDirectoryName(path);
            Directory.CreateDirectory(dir);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var writer = XmlWriter.Create(fs, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineHandling = NewLineHandling.Entitize }))
                    {
                        serializer.Serialize(writer, data);
                    }

                    fs.Flush(true);
                }

                if (File.Exists(path))
                {
                    if (own)
                    {
                        string daily = Path.Combine(dir, "daily-" + DateTime.Today.ToString("yyyyMMdd") + ".xml");
                        if (!File.Exists(daily))
                        {
                            File.Copy(path, daily);
                            foreach (var old in Directory.GetFiles(dir, "daily-????????.xml").OrderByDescending(n => n).Skip(14))
                                try
                                {
                                    File.Delete(old);
                                }
                                catch (IOException)
                                {
                                }
                        }
                    }

                    File.Replace(temp, path, own ? path + ".bak" : null);
                }
                else
                    File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
        }
    }

    public static class Utils
    {
        public static DateTime Monday(DateTime d)
        {
            return d.Date.AddDays(-(((int)d.DayOfWeek + 6) % 7));
        }

        public static bool ParseClock(string t, out TimeSpan v)
        {
            return TimeSpan.TryParseExact((t ?? "").Replace('：', ':').Trim(), new[] { "h\\:mm", "hh\\:mm" }, CultureInfo.InvariantCulture, out v) && v.TotalHours < 24;
        }

        public static string Day(DateTime d)
        {
            return "星期" + "日一二三四五六"[(int)d.DayOfWeek];
        }

        public static string Date(DateTime d)
        {
            return d.ToString(d.Year == DateTime.Today.Year ? "M月d日" : "yyyy年M月d日");
        }

        public static string Length(int s)
        {
            return s >= 3600 ? s / 3600 + " 小时 " + s % 3600 / 60 + " 分" : s >= 60 ? s / 60 + " 分钟" : s + " 秒";
        }

        public static string Reading(int s)
        {
            return (s >= 3600 ? (s / 3600).ToString("00") + ":" : "") + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }
}
