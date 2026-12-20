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
        string paper, rail, pane, ink, muted, weak, line, hover, tint, blue, solid, green, red, orange, purple, softGreen, softRed, softOrange;
        string[] ranks;
        bool night;
        static readonly string[] ranksText =
        {
            "未分配",
            "重要且紧急",
            "重要不紧急",
            "不重要但紧急",
            "不重要不紧急"
        };
        static readonly string[] types =
        {
            "任务",
            "事件",
            "备注",
            "计划"
        };
        static readonly string[] pages =
        {
            "任务",
            "日历",
            "四象限",
            "番茄钟",
            "习惯"
        };
        static readonly string[] pageIcons =
        {
            "tasks",
            "cal",
            "grid",
            "timer",
            "habit"
        };
        static readonly string[] week =
        {
            "一",
            "二",
            "三",
            "四",
            "五",
            "六",
            "日"
        };
        static readonly Dictionary<string, string> paths = new Dictionary<string, string>
        {
            {
                "tasks",
                "M19,11 V19 Q19,21 17,21 H5 Q3,21 3,19 V6 Q3,4 5,4 H15 M8,11 L11.3,14.3 L21,4.5"
            },
            {
                "cal",
                "M4,5 H20 Q21,5 21,7 V19 Q21,21 19,21 H5 Q3,21 3,19 V7 Q3,5 4,5 Z M3,10 H21 M7,3 V7 M17,3 V7 M7,14 H9 M12,14 H14 M7,17.5 H9"
            },
            {
                "grid",
                "M3,3 H10 V10 H3 Z M14,3 H21 V10 H14 Z M3,14 H10 V21 H3 Z M14,14 H21 V21 H14 Z"
            },
            {
                "timer",
                "M12,5 A8,8 0 1 1 12,21 A8,8 0 1 1 12,5 Z M10,2 H14 M12,2 V5 M18,7 L20.5,4.5 M12,9 V13 L15,15"
            },
            {
                "habit",
                "M20.5,11 A8.5,8.5 0 1 1 14.5,4 M16,12 A4,4 0 1 1 12,8 M12,12 L21,3 M17,7 V3 M17,7 H21"
            },
            {
                "inbox",
                "M3,13 L6,5 H18 L21,13 V19 H3 Z M3,13 H8 L10,16 H14 L16,13 H21"
            },
            {
                "sun",
                "M17,12 A5,5 0 1 1 7,12 A5,5 0 1 1 17,12 M12,2 V4 M12,20 V22 M2,12 H4 M20,12 H22 M5,5 L6.5,6.5 M17.5,17.5 L19,19 M5,19 L6.5,17.5 M17.5,6.5 L19,5"
            },
            {
                "all",
                "M8,6 H21 M8,12 H21 M8,18 H21 M3,6 H4 M3,12 H4 M3,18 H4"
            },
            {
                "plan",
                "M5,22 V3 Q8,1 13,4 Q17,6 21,3 V14 Q17,17 12,14 Q9,12 5,14"
            },
            {
                "folder",
                "M2.5,6 Q2.5,4.5 4,4.5 H10 L12.5,7.5 H20 Q21.5,7.5 21.5,9 V18 Q21.5,20 19.5,20 H4.5 Q2.5,20 2.5,18 Z"
            },
            {
                "check",
                "M5,12 L10,17 L20,6"
            },
            {
                "ok",
                "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 Z M8,12 L11,15 L16,9"
            },
            {
                "trash",
                "M3,6 H21 M6,6 L7,21 H17 L18,6 M9,6 V3 H15 V6 M10,10 V17 M14,10 V17"
            },
            {
                "set",
                "M4,6 H10 M14,6 H20 M4,12 H6 M10,12 H20 M4,18 H14 M18,18 H20 M14,6 A2,2 0 1 1 10,6 A2,2 0 1 1 14,6 M10,12 A2,2 0 1 1 6,12 A2,2 0 1 1 10,12 M18,18 A2,2 0 1 1 14,18 A2,2 0 1 1 18,18"
            },
            {
                "search",
                "M17,10 A7,7 0 1 1 3,10 A7,7 0 1 1 17,10 Z M15,15 L21,21"
            },
            {
                "plus",
                "M5,12 H19 M12,5 V19"
            },
            {
                "close",
                "M6,6 L18,18 M6,18 L18,6"
            },
            {
                "left",
                "M15,5 L8,12 L15,19"
            },
            {
                "right",
                "M9,5 L16,12 L9,19"
            },
            {
                "down",
                "M6,9 L12,15 L18,9"
            },
            {
                "clock",
                "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 Z M12,7 V12 L16,14"
            },
            {
                "note",
                "M5,3 H15 L20,8 V21 H5 Z M15,3 V8 H20 M9,12 H16 M9,16 H14"
            },
            {
                "edit",
                "M4,16 L16.5,3.5 L20.5,7.5 L8,20 L3,21 Z M14,6 L18,10"
            },
            {
                "back",
                "M9,5 L3,11 L9,17 M3,11 H14 Q21,11 20,19"
            },
            {
                "star",
                "M12,3 L14.8,9 L21.5,9.8 L16.5,14.5 L17.7,21 L12,17.8 L6.3,21 L7.5,14.5 L2.5,9.8 L9.2,9 Z"
            },
            {
                "play",
                "M6.5,4 L20,12 L6.5,20 Z"
            },
            {
                "pause",
                "M8,5 V19 M16,5 V19"
            },
            {
                "reset",
                "M3,11 A9,9 0 1 1 6,19 M3,4 V11 H10"
            },
            {
                "alarm",
                "M5,16 Q6,13 6,9 A6,6 0 0 1 18,9 Q18,14 20,17 H4 Z M10,20 Q12,23 14,20"
            },
            {
                "move",
                "M4,12 H20 M14,6 L20,12 L14,18"
            },
            {
                "logo",
                "M6,11.5 L10.5,16 L18.5,7.5"
            }
        };
        readonly Dictionary<string, SolidColorBrush> palette = new Dictionary<string, SolidColorBrush>();
        SolidColorBrush C(string c)
        {
            if (!palette.ContainsKey(c))
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
                b.Freeze();
                palette[c] = b;
            }

            return palette[c];
        }

        void ApplyTheme()
        {
            night = data.Theme == 2;
            if (data.Theme == 0)
                try
                {
                    night = Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1)) == 0;
                }
                catch
                {
                }

            paper = night ? "#1C2028" : "#FFFFFF";
            rail = night ? "#151922" : "#F2F5FA";
            pane = night ? "#191D25" : "#F8F9FC";
            ink = night ? "#EBF0F8" : "#20283A";
            muted = night ? "#B1BDCE" : "#5E6B80";
            weak = night ? "#99A6B9" : "#778398";
            line = night ? "#343C49" : "#E5E9F0";
            hover = night ? "#2B3342" : "#F0F3F8";
            tint = night ? "#263958" : "#E7EFFF";
            blue = night ? "#8DB7FF" : "#315FD2";
            solid = night ? "#3F6ED5" : "#3667DC";
            red = night ? "#FC9499" : "#CE495A";
            green = night ? "#69D6B6" : "#118365";
            orange = night ? "#F0B36A" : "#AE6416";
            purple = night ? "#B9A6F5" : "#8063C3";
            softGreen = night ? "#223E3B" : "#E1F5EE";
            softRed = night ? "#482E39" : "#FDECEE";
            softOrange = night ? "#413426" : "#FCF1E0";
            ranks = new[]
            {
                muted,
                red,
                orange,
                blue,
                green
            };
            Background = C(paper);
            root.Background = C(paper);
            Foreground = C(ink);
            Resources.Clear();
            FormStyles();
            Resources[SystemColors.WindowBrushKey] = C(paper);
            Resources[SystemColors.WindowTextBrushKey] = C(ink);
            Resources[SystemColors.ControlBrushKey] = C(pane);
            Resources[SystemColors.ControlTextBrushKey] = C(ink);
            Resources[SystemColors.ScrollBarBrushKey] = C(rail);
            string ns = " xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";
            foreach (string name in new[]
            {
                "plain",
                "fill",
                "thin"
            }

            )
            {
                string over = name == "fill" ? "<Setter TargetName='r' Property='Opacity' Value='0.86'/>" : "<Setter TargetName='r' Property='Background' Value='" + (name == "plain" ? hover : tint) + "'/>";
                Resources[name] = XamlReader.Parse("<Style " + ns + @" TargetType='Button'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
            <Border x:Name='r' Background='{TemplateBinding Background}' CornerRadius='7' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>
            <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}' RecognizesAccessKey='False'/></Border>
            <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'>" + over + @"</Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='r' Property='Opacity' Value='0.66'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='r' Property='Opacity' Value='0.45'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='r' Property='BorderBrush' Value='" + blue + @"'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
            }

            Resources[typeof(TextBox)] = (Style)XamlReader.Parse("<Style " + ns + @" TargetType='TextBox'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='b' CornerRadius='6' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'><ScrollViewer x:Name='PART_ContentHost'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='" + blue + "'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        }

        static Thickness M(double l = 0, double t = 0, double r = 0, double b = 0)
        {
            return new Thickness(l, t, r, b);
        }

        TextBlock T(string s, double size = 14, string col = null, bool bold = false)
        {
            return new TextBlock
            {
                Text = s,
                FontSize = size,
                Foreground = C(col ?? ink),
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        FrameworkElement I(string key, string col = null, double n = 18)
        {
            var panel = new Canvas
            {
                Width = 24,
                Height = 24
            };
            panel.Children.Add(new StrokePath { Data = Geometry.Parse(paths[key]), Stroke = C(col ?? muted), StrokeThickness = key == "logo" ? 2.8 : key == "check" ? 2.4 : 1.75, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
            return new Viewbox
            {
                Width = n,
                Height = n,
                Child = panel,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        Grid G(string widths = "*", string heights = "*")
        {
            var g = new Grid();
            foreach (string v in widths.Split(' '))
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = Len(v) });
            foreach (string v in heights.Split(' '))
                g.RowDefinitions.Add(new RowDefinition { Height = Len(v) });
            return g;
        }

        static GridLength Len(string s)
        {
            return s == "a" ? GridLength.Auto : s.EndsWith("*") ? new GridLength(s == "*" ? 1 : Double.Parse(s.TrimEnd('*'), CultureInfo.InvariantCulture), GridUnitType.Star) : new GridLength(Double.Parse(s, CultureInfo.InvariantCulture));
        }

        static E Put<E>(Panel p, E e, int col = 0, int row = 0, Thickness? m = null, int span = 1)
            where E : FrameworkElement
        {
            if (m.HasValue)
                e.Margin = m.Value;
            if (col > 0)
                Grid.SetColumn(e, col);
            if (row > 0)
                Grid.SetRow(e, row);
            if (span > 1)
                Grid.SetColumnSpan(e, span);
            p.Children.Add(e);
            return e;
        }

        static StackPanel Row()
        {
            return new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        Border Box(UIElement e, string bg = null, double radius = 8, Thickness? pad = null, string edge = null)
        {
            return new Border
            {
                Background = bg == null ? Brushes.Transparent : C(bg),
                Child = e,
                CornerRadius = new CornerRadius(radius),
                Padding = pad ?? M(),
                BorderBrush = edge == null ? null : C(edge),
                BorderThickness = new Thickness(edge == null ? 0 : 1)
            };
        }

        Border Rule()
        {
            return new Border
            {
                Height = 1,
                Background = C(line),
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        ScrollViewer Scroll(UIElement e)
        {
            return new ScrollViewer
            {
                Content = e,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                CanContentScroll = false,
                Focusable = false
            };
        }

        Button B(object content, Action click, string bg = null, string col = null, Thickness? pad = null, string style = "plain", string tip = null)
        {
            var b = new Button
            {
                Content = content,
                Style = (Style)Resources[style],
                Cursor = Cursors.Hand,
                Background = bg == null ? Brushes.Transparent : C(bg),
                Foreground = C(col ?? ink),
                Padding = pad ?? M(11, 7, 11, 7),
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                FontSize = 14,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                ToolTip = tip
            };
            if (click != null)
                b.Click += delegate
                {
                    click();
                };
            return b;
        }

        new Button Icon(string key, Action act, string title, string col = null, double size = 18)
        {
            var b = B(I(key, col, size), act, null, null, new Thickness(6), "plain", title);
            System.Windows.Automation.AutomationProperties.SetName(b, title);
            return b;
        }

        Button ActionButton(string s, Action a, string icon = null, bool main = false)
        {
            string fg = main ? "#ffffff" : ink;
            var row = Row();
            if (icon != null)
                Put(row, I(icon, main ? fg : muted, 16), 0, 0, M(0, 0, 6));
            Put(row, T(s, 14, fg, main));
            var b = B(row, a, main ? solid : paper, fg, M(13, 7, 13, 7), main ? "fill" : "plain");
            if (!main)
                b.BorderBrush = C(line);
            b.MinHeight = 35;
            return b;
        }

        Button Badge(string s, bool selected, Action act)
        {
            var b = B(s, act, selected ? paper : null, selected ? blue : muted, M(12, 5, 12, 5), selected ? "fill" : "plain");
            b.FontSize = 13;
            b.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
            return b;
        }

        Border Tabs(string[] names, int active, Action<int> change, params int[] codes)
        {
            var r = Row();
            for (int i = 0; i < names.Length; i++)
            {
                int j = codes.Length == 0 ? i : codes[i];
                Put(r, Badge(names[i], j == active, () => change(j)));
            }

            return Box(r, hover, 8, new Thickness(3));
        }

        TextBox Input(string value = "", int height = 37, int size = 14)
        {
            return new TextBox
            {
                Text = value,
                FontSize = size,
                Height = height,
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = C(paper),
                Foreground = C(ink),
                CaretBrush = C(ink),
                BorderBrush = C(line),
                BorderThickness = new Thickness(1),
                Padding = M(10, 5, 10, 5)
            };
        }

        TextBox Memo(string value, int height)
        {
            var t = Input(value, height);
            t.TextWrapping = TextWrapping.Wrap;
            t.AcceptsReturn = true;
            t.VerticalContentAlignment = VerticalAlignment.Top;
            t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            t.Padding = new Thickness(10);
            return t;
        }

        Grid Hint(TextBox t, string hint, double offset = 12)
        {
            var g = G();
            Put(g, t);
            var tip = Put(g, T(hint, t.FontSize, weak), 0, 0, M(offset, 0, 6));
            tip.IsHitTestVisible = false;
            tip.VerticalAlignment = t.VerticalContentAlignment;
            if (t.AcceptsReturn)
                tip.Margin = M(offset, 10, 6);
            Action update = () => tip.Visibility = t.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            t.TextChanged += delegate
            {
                update();
            };
            update();
            return g;
        }

        CheckBox Check(string s, bool v)
        {
            return new CheckBox
            {
                Content = s,
                IsChecked = v,
                Foreground = C(ink),
                FontSize = 14,
                Cursor = Cursors.Hand,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = M(1, 7, 0, 7)
            };
        }

        ComboBox Combo(IEnumerable<string> options, int index)
        {
            var b = new ComboBox
            {
                Height = 37,
                MaxDropDownHeight = 330,
                Style = (Style)Resources["pick"],
                ItemContainerStyle = (Style)Resources["pickrow"],
                FontSize = 14
            };
            foreach (var option in options)
                b.Items.Add(option);
            b.SelectedIndex = Math.Max(0, Math.Min(index, b.Items.Count - 1));
            return b;
        }

        DatePicker DateInput(DateTime? date)
        {
            var d = new DatePicker
            {
                SelectedDate = date,
                SelectedDateFormat = DatePickerFormat.Short,
                Height = 37,
                Padding = M(5, 4, 4, 4),
                VerticalContentAlignment = VerticalAlignment.Center,
                FirstDayOfWeek = DayOfWeek.Monday,
                FontSize = 14,
                Foreground = C("#20283A"),
                BorderBrush = C("#D5DBE4"),
                Background = Brushes.White,
                DisplayDateStart = new DateTime(1900, 1, 1),
                DisplayDateEnd = new DateTime(2200, 12, 31)
            };
            d.Style = (Style)Resources["date"];
            d.Resources[SystemColors.WindowBrushKey] = Brushes.White;
            d.Resources[SystemColors.WindowTextBrushKey] = Brushes.Black;
            d.Resources[SystemColors.ControlTextBrushKey] = Brushes.Black;
            return d;
        }

        StackPanel Field(string name, FrameworkElement elem)
        {
            var s = new StackPanel
            {
                Margin = M(0, 0, 0, 15)
            };
            Put(s, T(name, 13, muted), 0, 0, M(1, 0, 0, 6));
            Put(s, elem);
            return s;
        }

        Grid Pair(FrameworkElement a, FrameworkElement b)
        {
            var g = G("* 12 *");
            Put(g, a);
            Put(g, b, 2);
            return g;
        }

        TextBlock Paragraph(string text, int size = 13)
        {
            var t = T(text, size, muted);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.None;
            t.LineHeight = size * 1.65;
            return t;
        }

        Grid Head(string title, string subtitle, params FrameworkElement[] btns)
        {
            var g = G("* a");
            var l = Put(g, new StackPanel());
            l.VerticalAlignment = VerticalAlignment.Center;
            Put(l, T(title, 25, ink, true));
            if (!String.IsNullOrEmpty(subtitle))
                Put(l, T(subtitle, 13, muted), 0, 0, M(0, 5));
            var r = Put(g, Row(), 1);
            foreach (var b in btns)
                if (b != null)
                    Put(r, b, 0, 0, M(8));
            return g;
        }

        void Section(Panel p, string text, int count = -1)
        {
            var row = Put(p, Row(), 0, 0, M(0, 18, 0, 9));
            Put(row, T(text, 14, ink, true));
            if (count >= 0)
                Put(row, T(count.ToString(), 13, weak), 0, 0, M(9));
        }

        void Empty(Panel p, string key, string text, string hint = "", int gap = 42)
        {
            var s = Put(p, new StackPanel { HorizontalAlignment = HorizontalAlignment.Center }, 0, 0, M(0, gap, 0, gap));
            var mark = Put(s, Box(I(key, blue, 24), tint, 16, new Thickness(13)));
            mark.HorizontalAlignment = HorizontalAlignment.Center;
            Put(s, T(text, 15, muted, true), 0, 0, M(0, 13)).HorizontalAlignment = HorizontalAlignment.Center;
            if (hint != "")
                Put(s, T(hint, 13, weak), 0, 0, M(0, 6)).HorizontalAlignment = HorizontalAlignment.Center;
        }

        void LaterFocus(Control b)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (b.IsVisible)
                    b.Focus();
            }));
        }

        bool Number(TextBox t, int min, int max, out int n)
        {
            if (int.TryParse(t.Text, out n) && n >= min && n <= max)
                return true;
            Toast("请输入 " + min + " 到 " + max + " 之间的整数");
            t.Focus();
            t.SelectAll();
            return false;
        }

        bool Ask(string text)
        {
            return MessageBox.Show(this, text, "日序", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) == MessageBoxResult.OK;
        }

        void Enter(TextBox box, Action submit)
        {
            box.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter && !e.IsRepeat)
                {
                    e.Handled = true;
                    submit();
                }
            };
        }
    }
}
