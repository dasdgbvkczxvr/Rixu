// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.IO;
using System.Threading;
using System.Globalization;
using System.Windows.Threading;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("日序")]
[assembly: AssemblyDescription("日历、计划与专注")]
[assembly: AssemblyProduct("日序")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
namespace Rixu
{
    public static class Program
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
        public static int Error(string message)
        {
            MessageBox.Show(message, "日序", MessageBoxButton.OK, MessageBoxImage.Warning);
            return 1;
        }

        [STAThread]
        public static int Main(string[] args)
        {
            SetProcessDPIAware();
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("zh-CN");
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
            var app = new Application();
#if QA
        return Verify.Check(args);
#else
            try
            {
                bool first;
                using (var gate = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\RiXu_66A5645B_Show", out first))
                {
                    if (!first)
                    {
                        gate.Set();
                        return 0;
                    }

                    Data data;
                    if (File.Exists(Disk.FileName))
                    {
                        try
                        {
                            data = Disk.Read(Disk.FileName);
                        }
                        catch (Exception)
                        {
                            string bak = Disk.FileName + ".bak";
                            if (!File.Exists(bak) || MessageBox.Show("主数据暂时无法读取。要从上次保存的副本恢复吗？原文件将另存保留。", "日序", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                                return Error("为保护数据，本次未写入。可检查以下目录中的备份。\n" + Disk.Root);
                            data = Disk.Read(bak);
                            File.Copy(Disk.FileName, Path.Combine(Disk.Root, "unreadable-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".xml"));
                            Disk.Write(data, Disk.FileName, false);
                        }
                    }
                    else
                        data = Data.Initial();
                    var w = new Rixu.Main(data);
                    var interop = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(450)
                    };
                    interop.Tick += delegate
                    {
                        if (gate.WaitOne(0))
                            w.Reveal();
                    };
                    interop.Start();
                    int result = app.Run(w);
                    interop.Stop();
                    return result;
                }
            }
            catch (Exception ex)
            {
                try
                {
                    Directory.CreateDirectory(Disk.Root);
                    File.WriteAllText(Path.Combine(Disk.Root, "last-error.log"), ex.ToString());
                }
                catch
                {
                }

                return Error("运行中出现错误。已保留最近保存的数据。\n" + ex.GetBaseException().Message + "\n" + Disk.Root);
            }
#endif
        }
    }
}
