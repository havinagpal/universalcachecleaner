using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace UniversalCacheCleaner
{
    internal enum ButtonStyleKind
    {
        PrimaryBlue,
        PrimaryGreen,
        SecondaryOutline,
        AccentOutline,
        DangerRed
    }

    internal sealed class ThemePalette
    {
        public bool IsDark;
        public SolidColorBrush BgCanvas;
        public SolidColorBrush BgSurface;
        public SolidColorBrush BgHover;
        public SolidColorBrush BorderSubtle;
        public SolidColorBrush TrackArc;
        public SolidColorBrush TextPrimary;
        public SolidColorBrush TextSecondary;
        public SolidColorBrush Blue;
        public SolidColorBrush BlueHover;
        public SolidColorBrush BlueSoft;
        public SolidColorBrush BlueText;
        public SolidColorBrush PurpleArc;
        public SolidColorBrush Green;
        public SolidColorBrush GreenHover;
        public SolidColorBrush GreenSoft;
        public SolidColorBrush GreenBorder;
        public SolidColorBrush GreenText;
        public SolidColorBrush AmberSoft;
        public SolidColorBrush AmberBorder;
        public SolidColorBrush AmberText;
        public SolidColorBrush Red;
        public SolidColorBrush RedHover;
        public SolidColorBrush DisabledBg;
        public SolidColorBrush DisabledText;
    }

    internal static class GoogleTheme
    {
        public static readonly ThemePalette Light = new ThemePalette
        {
            IsDark = false,
            BgCanvas = Brush("#F8F9FA"),
            BgSurface = Brush("#FFFFFF"),
            BgHover = Brush("#F1F3F4"),
            BorderSubtle = Brush("#DADCE0"),
            TrackArc = Brush("#ECEEF1"),
            TextPrimary = Brush("#202124"),
            TextSecondary = Brush("#5F6368"),
            Blue = Brush("#2B6CF6"),
            BlueHover = Brush("#1B5AE0"),
            BlueSoft = Brush("#E8F0FE"),
            BlueText = Brush("#1A73E8"),
            PurpleArc = Brush("#6200EE"),
            Green = Brush("#188038"),
            GreenHover = Brush("#137333"),
            GreenSoft = Brush("#E6F4EA"),
            GreenBorder = Brush("#CEEAD6"),
            GreenText = Brush("#137333"),
            AmberSoft = Brush("#FEF7E0"),
            AmberBorder = Brush("#FDE293"),
            AmberText = Brush("#B06000"),
            Red = Brush("#D93025"),
            RedHover = Brush("#B3261E"),
            DisabledBg = Brush("#E8EAED"),
            DisabledText = Brush("#9AA0A6")
        };

        public static readonly ThemePalette Dark = new ThemePalette
        {
            IsDark = true,
            BgCanvas = Brush("#0F141C"),
            BgSurface = Brush("#171E29"),
            BgHover = Brush("#1F2937"),
            BorderSubtle = Brush("#2A3444"),
            TrackArc = Brush("#232B38"),
            TextPrimary = Brush("#F1F5F9"),
            TextSecondary = Brush("#94A3B8"),
            Blue = Brush("#2563EB"),
            BlueHover = Brush("#1D4ED8"),
            BlueSoft = Brush("#1E3A8A"),
            BlueText = Brush("#93C5FD"),
            PurpleArc = Brush("#8B5CF6"),
            Green = Brush("#16A34A"),
            GreenHover = Brush("#15803D"),
            GreenSoft = Brush("#064E3B"),
            GreenBorder = Brush("#065F46"),
            GreenText = Brush("#6EE7B7"),
            AmberSoft = Brush("#451A03"),
            AmberBorder = Brush("#78350F"),
            AmberText = Brush("#FCD34D"),
            Red = Brush("#DC2626"),
            RedHover = Brush("#B91C1C"),
            DisabledBg = Brush("#1F2937"),
            DisabledText = Brush("#64748B")
        };

        public static ThemePalette Current = Light;

        public static void SetDarkMode(bool dark)
        {
            Current = dark ? Dark : Light;
        }

        public static SolidColorBrush Brush(string hex)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            var b = new SolidColorBrush(color);
            b.Freeze();
            return b;
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes <= 0) return "0 MB";
            double gb = bytes / (1024.0 * 1024.0 * 1024.0);
            if (gb >= 1.0) return string.Format("{0:0.00} GB", gb);
            double mb = bytes / (1024.0 * 1024.0);
            if (mb >= 0.1) return string.Format("{0:0.0} MB", mb);
            double kb = bytes / 1024.0;
            return string.Format("{0:0} KB", kb);
        }

        public static void FormatSplit(long bytes, out string numberPart, out string unitPart)
        {
            if (bytes <= 0)
            {
                numberPart = "0.0";
                unitPart = "MB";
                return;
            }
            double gb = bytes / (1024.0 * 1024.0 * 1024.0);
            if (gb >= 1.0)
            {
                numberPart = string.Format("{0:0.00}", gb);
                unitPart = "GB";
                return;
            }
            double mb = bytes / (1024.0 * 1024.0);
            if (mb >= 0.1)
            {
                numberPart = string.Format("{0:0.0}", mb);
                unitPart = "MB";
                return;
            }
            numberPart = string.Format("{0:0}", bytes / 1024.0);
            unitPart = "KB";
        }

        public static ControlTemplate RoundedButtonTemplate(double radius)
        {
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "bd";
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(contentFactory);

            var template = new ControlTemplate(typeof(Button));
            template.VisualTree = borderFactory;
            return template;
        }

        private static void ResolveButtonColors(ButtonStyleKind kind, ThemePalette p, out SolidColorBrush bg, out SolidColorBrush hoverBg, out SolidColorBrush fg, out SolidColorBrush borderBrush, out double borderThickness)
        {
            borderThickness = 0;
            if (kind == ButtonStyleKind.PrimaryBlue)
            {
                bg = p.Blue; hoverBg = p.BlueHover; fg = Brush("#FFFFFF"); borderBrush = p.Blue;
            }
            else if (kind == ButtonStyleKind.PrimaryGreen)
            {
                bg = p.Green; hoverBg = p.GreenHover; fg = Brush("#FFFFFF"); borderBrush = p.Green;
            }
            else if (kind == ButtonStyleKind.DangerRed)
            {
                bg = p.Red; hoverBg = p.RedHover; fg = Brush("#FFFFFF"); borderBrush = p.Red;
            }
            else if (kind == ButtonStyleKind.AccentOutline)
            {
                bg = p.BgSurface; hoverBg = p.IsDark ? p.BgHover : Brush("#F1F5FE"); fg = p.BlueText; borderBrush = p.BorderSubtle; borderThickness = 1;
            }
            else
            {
                bg = p.BgSurface; hoverBg = p.BgHover; fg = p.TextSecondary; borderBrush = p.BorderSubtle; borderThickness = 1;
            }
        }

        public static void ApplyButtonStyle(Button btn)
        {
            if (btn == null || !(btn.Tag is ButtonStyleKind)) return;
            var kind = (ButtonStyleKind)btn.Tag;
            ThemePalette p = Current;
            SolidColorBrush bg, hoverBg, fg, borderBrush;
            double bt;
            ResolveButtonColors(kind, p, out bg, out hoverBg, out fg, out borderBrush, out bt);

            btn.BorderThickness = new Thickness(bt);
            btn.BorderBrush = borderBrush;
            if (btn.IsEnabled)
            {
                btn.Background = bg;
                btn.Foreground = fg;
            }
            else
            {
                btn.Background = p.DisabledBg;
                btn.Foreground = p.DisabledText;
            }
        }

        public static Button CreateButton(string text, ButtonStyleKind kind, double height, double radius)
        {
            bool isHeroOrDialog = height >= 32.0;
            double capsuleRadius = Math.Max(radius, height / 2.0);
            var btn = new Button
            {
                Content = text,
                Tag = kind,
                Height = height,
                Padding = isHeroOrDialog ? new Thickness(22, 0, 22, 0) : new Thickness(14, 0, 14, 0),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = isHeroOrDialog ? 13 : 11.5,
                FontWeight = FontWeights.Normal,
                Cursor = Cursors.Hand,
                Template = RoundedButtonTemplate(capsuleRadius)
            };

            ApplyButtonStyle(btn);

            btn.MouseEnter += delegate
            {
                if (!btn.IsEnabled) return;
                SolidColorBrush bg, hoverBg, fg, borderBrush;
                double bt;
                ResolveButtonColors(kind, Current, out bg, out hoverBg, out fg, out borderBrush, out bt);
                btn.Background = hoverBg;
            };
            btn.MouseLeave += delegate { ApplyButtonStyle(btn); };
            btn.IsEnabledChanged += delegate { ApplyButtonStyle(btn); };
            return btn;
        }

        public static Border CreatePill(string text, SolidColorBrush bg, SolidColorBrush fg)
        {
            var lbl = new TextBlock
            {
                Text = text,
                Foreground = fg,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            };
            return new Border
            {
                Background = bg,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 2, 8, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = lbl
            };
        }

        public static ImageSource LoadAppIcon()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                {
                    if (ico != null)
                    {
                        return Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle,
                            Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                    }
                }
            }
            catch
            {
            }
            return null;
        }
    }

    internal sealed class DonutSegmentData
    {
        public string Label;
        public long Bytes;
        public SolidColorBrush Color;
    }

    internal sealed class StorageDonutControl : Grid
    {
        private const double CenterX = 105.0;
        private const double CenterY = 105.0;
        private const double Radius = 82.0;

        private readonly System.Windows.Shapes.Path _trackPath;
        private readonly System.Windows.Shapes.Path _spinArc;
        private readonly List<System.Windows.Shapes.Path> _segmentPaths = new List<System.Windows.Shapes.Path>();
        private readonly Border _iconCircle;
        private readonly System.Windows.Shapes.Path _broomIcon;
        private readonly System.Windows.Shapes.Path _checkIcon;
        private readonly TextBlock _totalText;
        private readonly TextBlock _subText;

        private readonly DispatcherTimer _animTimer;
        private bool _spinning;
        private double _spinAngle = -90.0;
        private double _targetBytes;
        private double _currentBytes;
        private double _targetReveal = 1.0;
        private double _currentReveal = 1.0;
        private string _mode = "ready"; // "ready" | "scanning" | "scanned" | "cleaning" | "cleaned"
        private List<DonutSegmentData> _segments = new List<DonutSegmentData>();

        public StorageDonutControl()
        {
            Width = 210;
            Height = 210;
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;

            var canvas = new Canvas { Width = 210, Height = 210 };

            _trackPath = new System.Windows.Shapes.Path
            {
                StrokeThickness = 18,
                Data = BuildCircleGeometry()
            };
            canvas.Children.Add(_trackPath);

            for (int i = 0; i < 5; i++)
            {
                var segPath = new System.Windows.Shapes.Path
                {
                    StrokeThickness = 18,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Visibility = Visibility.Collapsed
                };
                _segmentPaths.Add(segPath);
                canvas.Children.Add(segPath);
            }

            _spinArc = new System.Windows.Shapes.Path
            {
                StrokeThickness = 18,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Visibility = Visibility.Collapsed
            };
            canvas.Children.Add(_spinArc);

            Children.Add(canvas);

            var centerStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _iconCircle = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };

            var iconHost = new Grid();
            _broomIcon = new System.Windows.Shapes.Path
            {
                Width = 18,
                Height = 18,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M 15,3 L 9,9 M 7,8 L 12,13 L 7,19 L 2,14 Z"),
                StrokeThickness = 2.0,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _checkIcon = new System.Windows.Shapes.Path
            {
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M 2,9 L 7,14 L 16,4"),
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            iconHost.Children.Add(_broomIcon);
            iconHost.Children.Add(_checkIcon);
            _iconCircle.Child = iconHost;
            centerStack.Children.Add(_iconCircle);

            _totalText = new TextBlock
            {
                Text = "0.0 MB",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 24,
                FontWeight = FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _subText = new TextBlock
            {
                Text = "ready to scan",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            centerStack.Children.Add(_totalText);
            centerStack.Children.Add(_subText);
            Children.Add(centerStack);

            _animTimer = new DispatcherTimer(DispatcherPriority.Render);
            _animTimer.Interval = TimeSpan.FromMilliseconds(16);
            _animTimer.Tick += OnAnimTick;

            ApplyTheme();
        }

        private static Geometry BuildCircleGeometry()
        {
            return new EllipseGeometry(new Point(CenterX, CenterY), Radius, Radius);
        }

        private static Geometry BuildArc(double startDeg, double sweepDeg)
        {
            double clamped = Math.Max(0.5, Math.Min(359.5, sweepDeg));
            double startRad = startDeg * Math.PI / 180.0;
            double endRad = (startDeg + clamped) * Math.PI / 180.0;

            var p0 = new Point(CenterX + Radius * Math.Cos(startRad), CenterY + Radius * Math.Sin(startRad));
            var p1 = new Point(CenterX + Radius * Math.Cos(endRad), CenterY + Radius * Math.Sin(endRad));

            var seg = new ArcSegment(p1, new Size(Radius, Radius), 0, clamped > 180.0, SweepDirection.Clockwise, true);
            var fig = new PathFigure(p0, new PathSegment[] { seg }, false);
            return new PathGeometry(new PathFigure[] { fig });
        }

        public void SetReady()
        {
            _mode = "ready";
            _spinning = false;
            _targetBytes = 0;
            _currentBytes = 0;
            _segments = new List<DonutSegmentData>();
            _broomIcon.Visibility = Visibility.Visible;
            _checkIcon.Visibility = Visibility.Collapsed;
            _spinArc.Visibility = Visibility.Collapsed;
            foreach (System.Windows.Shapes.Path sp in _segmentPaths) sp.Visibility = Visibility.Collapsed;
            _totalText.Text = "0.0 MB";
            _subText.Text = "ready to scan";
            ApplyTheme();
            _animTimer.Stop();
        }

        public void SetActive(string mode, long liveBytes, string subText)
        {
            _mode = mode;
            _spinning = true;
            _targetBytes = Math.Max(0, liveBytes);
            _subText.Text = subText;
            _broomIcon.Visibility = Visibility.Visible;
            _checkIcon.Visibility = Visibility.Collapsed;
            foreach (System.Windows.Shapes.Path sp in _segmentPaths) sp.Visibility = Visibility.Collapsed;
            _spinArc.Visibility = Visibility.Visible;
            _spinArc.Stroke = (mode == "cleaning") ? GoogleTheme.Current.PurpleArc : GoogleTheme.Current.Blue;
            ApplyTheme();
            if (!_animTimer.IsEnabled) _animTimer.Start();
        }

        public void SetScannedSegments(List<DonutSegmentData> segments, long totalBytes)
        {
            _mode = "scanned";
            _spinning = false;
            _spinArc.Visibility = Visibility.Collapsed;
            _broomIcon.Visibility = Visibility.Visible;
            _checkIcon.Visibility = Visibility.Collapsed;
            _segments = segments ?? new List<DonutSegmentData>();
            _targetBytes = Math.Max(0, totalBytes);
            _currentReveal = 0.05;
            _targetReveal = 1.0;
            _subText.Text = "reclaimable junk";
            ApplyTheme();
            if (!_animTimer.IsEnabled) _animTimer.Start();
        }

        public void SetCleaned(long freedBytes)
        {
            _mode = "cleaned";
            _spinning = false;
            _spinArc.Visibility = Visibility.Collapsed;
            _broomIcon.Visibility = Visibility.Collapsed;
            _checkIcon.Visibility = Visibility.Visible;
            _segments = new List<DonutSegmentData>();
            foreach (System.Windows.Shapes.Path sp in _segmentPaths) sp.Visibility = Visibility.Collapsed;
            _targetBytes = Math.Max(0, freedBytes);
            _currentBytes = _targetBytes;
            _totalText.Text = GoogleTheme.FormatBytes(freedBytes);
            _subText.Text = "cleaned safely";

            // Draw full crisp green completion ring
            if (freedBytes > 0 && _segmentPaths.Count > 0)
            {
                _segmentPaths[0].Stroke = GoogleTheme.Current.Green;
                _segmentPaths[0].Data = BuildArc(-90.0, 359.5);
                _segmentPaths[0].Visibility = Visibility.Visible;
            }
            ApplyTheme();
            _animTimer.Stop();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double diffBytes = _targetBytes - _currentBytes;
            _currentBytes = (Math.Abs(diffBytes) < 1024.0) ? _targetBytes : (_currentBytes + diffBytes * 0.22);
            _totalText.Text = GoogleTheme.FormatBytes((long)Math.Round(_currentBytes));

            if (_spinning)
            {
                _spinAngle = (_spinAngle + 7.5) % 360.0;
                _spinArc.Data = BuildArc(_spinAngle, 115.0);
                return;
            }

            double diffRev = _targetReveal - _currentReveal;
            if (Math.Abs(diffRev) < 0.008 && Math.Abs(diffBytes) < 1024.0)
            {
                _currentReveal = _targetReveal;
                _animTimer.Stop();
            }
            else
            {
                _currentReveal += diffRev * 0.18;
            }

            RenderSegments(_currentReveal);
        }

        private void RenderSegments(double revealFraction)
        {
            foreach (System.Windows.Shapes.Path sp in _segmentPaths) sp.Visibility = Visibility.Collapsed;

            var active = new List<DonutSegmentData>();
            long sum = 0;
            foreach (DonutSegmentData seg in _segments)
            {
                if (seg.Bytes > 0)
                {
                    active.Add(seg);
                    sum += seg.Bytes;
                }
            }
            if (sum <= 0 || active.Count == 0) return;

            double gapDeg = active.Count > 1 ? 10.0 : 0.0;
            double totalAvailable = (360.0 - active.Count * gapDeg) * revealFraction;
            double cursor = -90.0;

            for (int i = 0; i < active.Count && i < _segmentPaths.Count; i++)
            {
                double share = (double)active[i].Bytes / sum;
                double sweep = Math.Max(4.0, share * totalAvailable);
                _segmentPaths[i].Stroke = active[i].Color;
                _segmentPaths[i].Data = BuildArc(cursor, sweep);
                _segmentPaths[i].Visibility = Visibility.Visible;
                cursor += sweep + gapDeg;
            }
        }

        public void ApplyTheme()
        {
            ThemePalette p = GoogleTheme.Current;
            _trackPath.Stroke = p.TrackArc;
            _totalText.Foreground = p.TextPrimary;
            _subText.Foreground = p.TextSecondary;

            if (_mode == "cleaned")
            {
                _iconCircle.Background = p.GreenSoft;
                _checkIcon.Stroke = p.GreenText;
            }
            else
            {
                _iconCircle.Background = p.BlueSoft;
                _broomIcon.Stroke = p.BlueText;
                _broomIcon.Fill = p.BlueText;
            }

            if (_mode == "scanned" && !_spinning)
            {
                RenderSegments(_currentReveal);
            }
            else if (_mode == "cleaned" && _targetBytes > 0 && _segmentPaths.Count > 0)
            {
                _segmentPaths[0].Stroke = p.Green;
            }
        }
    }

    internal enum RunningAppsChoice
    {
        Cancel,
        CloseAppsAndClean,
        SkipAndContinue
    }

    internal sealed class RunningAppsPromptDialog : Window
    {
        public RunningAppsChoice Choice { get; private set; }

        public RunningAppsPromptDialog(Window owner, List<RunningAppInfo> runningApps)
        {
            Choice = RunningAppsChoice.Cancel;
            ThemePalette p = GoogleTheme.Current;

            Owner = owner;
            Title = "Apps Running in Background";
            Width = 490;
            Height = 290;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = p.BgCanvas;
            Icon = GoogleTheme.LoadAppIcon();
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            var root = new Grid { Margin = new Thickness(20) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var card = new Border
            {
                Background = p.BgSurface,
                BorderBrush = p.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18)
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = "Some selected apps are still open",
                Foreground = p.TextPrimary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var appNames = new List<string>();
            foreach (RunningAppInfo a in runningApps)
            {
                appNames.Add("• " + a.DisplayName);
            }

            stack.Children.Add(new TextBlock
            {
                Text = "For a full cleanup, close these apps first—or skip locked files and continue cleaning everything else:",
                Foreground = p.TextSecondary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            stack.Children.Add(new TextBlock
            {
                Text = string.Join(Environment.NewLine, appNames.ToArray()),
                Foreground = p.AmberText,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            });
            card.Child = stack;
            Grid.SetRow(card, 0);
            root.Children.Add(card);

            var btns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            Button cancelBtn = GoogleTheme.CreateButton("Cancel", ButtonStyleKind.AccentOutline, 34, 17);
            cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            cancelBtn.Click += delegate { Choice = RunningAppsChoice.Cancel; Close(); };

            Button skipBtn = GoogleTheme.CreateButton("Skip & Continue", ButtonStyleKind.AccentOutline, 34, 17);
            skipBtn.Margin = new Thickness(0, 0, 8, 0);
            skipBtn.Click += delegate { Choice = RunningAppsChoice.SkipAndContinue; Close(); };

            Button closeCleanBtn = GoogleTheme.CreateButton("Close Apps & Clean", ButtonStyleKind.PrimaryBlue, 34, 17);
            closeCleanBtn.Click += delegate { Choice = RunningAppsChoice.CloseAppsAndClean; Close(); };

            btns.Children.Add(cancelBtn);
            btns.Children.Add(skipBtn);
            btns.Children.Add(closeCleanBtn);
            Grid.SetRow(btns, 1);
            root.Children.Add(btns);

            Content = root;
        }
    }

    public sealed class CleanCompleteDialog : Window
    {
        public CleanCompleteDialog(Window owner, CleanRunSummary summary)
        {
            ThemePalette p = GoogleTheme.Current;
            Owner = owner;
            Title = "Cleanup Complete";
            Width = 540;
            Height = 370;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = p.BgCanvas;
            Icon = GoogleTheme.LoadAppIcon();
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            string freedStr = GoogleTheme.FormatBytes(summary.TotalBytesFreed);
            string shareText = ShareHelpers.BuildXShareText(summary.TotalBytesFreed, summary.ElapsedSeconds, ShareHelpers.GitHubRepoUrl);

            var root = new Grid { Margin = new Thickness(22, 18, 22, 18) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var card = new Border
            {
                Background = p.BgSurface,
                BorderBrush = p.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22, 18, 22, 18)
            };

            var stack = new StackPanel();

            // Checkmark emblem + headline
            var emblem = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(23),
                Background = p.GreenSoft,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            emblem.Child = new System.Windows.Shapes.Path
            {
                Width = 22,
                Height = 22,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M 3,10 L 8,15 L 18,4"),
                Stroke = p.GreenText,
                StrokeThickness = 2.6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            stack.Children.Add(emblem);

            stack.Children.Add(new TextBlock
            {
                Text = freedStr + " Cleaned!",
                Foreground = p.TextPrimary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 24,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            stack.Children.Add(new TextBlock
            {
                Text = string.Format("{0:N0} junk files removed in {1:0.00}s · {2:N0} locked skipped",
                    summary.TotalFilesDeleted, summary.ElapsedSeconds, summary.TotalSkippedLocked),
                Foreground = p.TextSecondary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 14)
            });

            // Optional Share preview box
            var previewBox = new Border
            {
                Background = p.BgCanvas,
                BorderBrush = p.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10)
            };
            var prevStack = new StackPanel();
            prevStack.Children.Add(new TextBlock
            {
                Text = "Love the space saved? Share it or star us on GitHub (optional):",
                Foreground = p.TextSecondary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 5)
            });
            prevStack.Children.Add(new TextBlock
            {
                Text = "\"" + shareText + "\"",
                Foreground = p.TextPrimary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17
            });
            previewBox.Child = prevStack;
            stack.Children.Add(previewBox);

            card.Child = stack;
            Grid.SetRow(card, 0);
            root.Children.Add(card);

            // Bottom capsule pills: Share on X | Star on GitHub | Done
            var btnGrid = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftBtns = new StackPanel { Orientation = Orientation.Horizontal };

            // X (Twitter) capsule button with crisp vector X logo
            Button xBtn = GoogleTheme.CreateButton("", ButtonStyleKind.AccentOutline, 36, 18);
            xBtn.Background = p.IsDark ? GoogleTheme.Brush("#FFFFFF") : GoogleTheme.Brush("#0F1419");
            xBtn.Foreground = p.IsDark ? GoogleTheme.Brush("#0F1419") : GoogleTheme.Brush("#FFFFFF");
            xBtn.BorderBrush = xBtn.Background;
            xBtn.Margin = new Thickness(0, 0, 8, 0);
            var xContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            xContent.Children.Add(new System.Windows.Shapes.Path
            {
                Width = 13,
                Height = 13,
                Stretch = Stretch.Uniform,
                Fill = xBtn.Foreground,
                Data = Geometry.Parse("M 18.244 2.25 H 21.552 L 14.325 10.51 L 22.827 21.75 H 16.17 L 10.956 14.933 L 4.99 21.75 H 1.68 L 9.41 12.915 L 1.254 2.25 H 8.08 L 12.793 8.481 Z M 17.083 19.77 H 18.916 L 7.084 4.126 H 5.117 Z"),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            xContent.Children.Add(new TextBlock
            {
                Text = "Share on X",
                Foreground = xBtn.Foreground,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            xBtn.Content = xContent;
            SolidColorBrush xNormalBg = (SolidColorBrush)xBtn.Background;
            SolidColorBrush xHoverBg = p.IsDark ? GoogleTheme.Brush("#E2E8F0") : GoogleTheme.Brush("#272C30");
            xBtn.MouseEnter += delegate { xBtn.Background = xHoverBg; };
            xBtn.MouseLeave += delegate { xBtn.Background = xNormalBg; };
            xBtn.Click += delegate
            {
                string intentUrl = ShareHelpers.BuildXShareUrl(summary.TotalBytesFreed, summary.ElapsedSeconds, ShareHelpers.GitHubRepoUrl);
                ShareHelpers.OpenUrl(intentUrl);
            };
            leftBtns.Children.Add(xBtn);

            // GitHub Star capsule button with crisp vector Star icon
            Button starBtn = GoogleTheme.CreateButton("", ButtonStyleKind.AccentOutline, 36, 18);
            var starContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            starContent.Children.Add(new System.Windows.Shapes.Path
            {
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                Fill = GoogleTheme.Brush("#F29900"),
                Data = Geometry.Parse("M 12,2 L 15.09,8.26 L 22,9.27 L 17,14.14 L 18.18,21.02 L 12,17.77 L 5.82,21.02 L 7,14.14 L 2,9.27 L 8.91,8.26 Z"),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            starContent.Children.Add(new TextBlock
            {
                Text = "Star on GitHub",
                Foreground = p.BlueText,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            starBtn.Content = starContent;
            starBtn.Click += delegate { ShareHelpers.OpenUrl(ShareHelpers.GitHubRepoUrl); };
            leftBtns.Children.Add(starBtn);

            Grid.SetColumn(leftBtns, 0);
            btnGrid.Children.Add(leftBtns);

            Button doneBtn = GoogleTheme.CreateButton("Done", ButtonStyleKind.PrimaryBlue, 36, 18);
            doneBtn.MinWidth = 96;
            doneBtn.Click += delegate { Close(); };
            Grid.SetColumn(doneBtn, 2);
            btnGrid.Children.Add(doneBtn);

            Grid.SetRow(btnGrid, 1);
            root.Children.Add(btnGrid);

            Content = root;
        }
    }

    public sealed class OnboardingWindow : Window
    {
        private static readonly string[][] Steps = new string[][]
        {
            new string[]
            {
                "Smart Background App Check",
                "If all browsers and Adobe apps are closed, cleanup runs straight away with zero prompts.",
                "If Chrome, Edge, or Adobe is still open when you click Clean, you can choose to close them for a 100% full cleanup or skip locked files and continue."
            },
            new string[]
            {
                "Quick Mode vs. Deep WinSxS",
                "Quick Mode scans and cleans Windows Temp, browser caches, GPU/NVIDIA shader & old driver caches, thumbnails, and Adobe previews in just seconds.",
                "Toggle 'Deep WinSxS' whenever you want Windows Update Component Cleanup, or check extra drives (D:\\, E:\\) to scan them too."
            },
            new string[]
            {
                "Live Storage Ring & Path Preview",
                "Click 'Scan Now' to preview reclaimable GBs on the live 360° storage donut with zero risk.",
                "Nothing is deleted during a scan. Click 'Paths' on any category row to inspect the exact folders before cleaning."
            },
            new string[]
            {
                "Safe by Design + Light & Dark Themes",
                "Passwords, cookies, bookmarks, Documents, Downloads, and .prproj/.aep/.lrcat project files are permanently blocked from deletion.",
                "Switch between Google Light and Dark mode anytime using the theme button in the top-right corner."
            }
        };

        private int _stepIndex;
        private readonly TextBlock _badgeText;
        private readonly TextBlock _stepCircleText;
        private readonly TextBlock _titleText;
        private readonly TextBlock _bodyText;
        private readonly TextBlock _subText;
        private readonly CheckBox _dontShowCheck;
        private readonly Button _backBtn;
        private readonly Button _nextBtn;
        private readonly List<Ellipse> _dots = new List<Ellipse>();

        public OnboardingWindow(Window owner)
        {
            ThemePalette p = GoogleTheme.Current;
            Owner = owner;
            Title = "Quick Guide — Universal Cache Cleaner";
            Width = 560;
            Height = 370;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = p.BgCanvas;
            Icon = GoogleTheme.LoadAppIcon();
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            var root = new Grid { Margin = new Thickness(22, 18, 22, 18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Top bar using Grid so Skip never stretches across the row
            var top = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _badgeText = new TextBlock
            {
                Foreground = p.BlueText,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_badgeText, 0);
            top.Children.Add(_badgeText);

            Button skipBtn = GoogleTheme.CreateButton("Skip", ButtonStyleKind.AccentOutline, 28, 14);
            skipBtn.Width = 68;
            skipBtn.HorizontalAlignment = HorizontalAlignment.Right;
            skipBtn.Click += delegate { FinishAndClose(); };
            Grid.SetColumn(skipBtn, 1);
            top.Children.Add(skipBtn);
            Grid.SetRow(top, 0);
            root.Children.Add(top);

            var card = new Border
            {
                Background = p.BgSurface,
                BorderBrush = p.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(22, 20, 22, 20)
            };
            var cardGrid = new Grid();
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            var stepCircle = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Background = p.BlueSoft,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _stepCircleText = new TextBlock
            {
                Foreground = p.BlueText,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            stepCircle.Child = _stepCircleText;
            titleRow.Children.Add(stepCircle);

            _titleText = new TextBlock
            {
                Foreground = p.TextPrimary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            titleRow.Children.Add(_titleText);
            Grid.SetRow(titleRow, 0);
            cardGrid.Children.Add(titleRow);

            var textStack = new StackPanel();
            _bodyText = new TextBlock
            {
                Foreground = p.TextPrimary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20,
                Margin = new Thickness(0, 0, 0, 10)
            };
            _subText = new TextBlock
            {
                Foreground = p.TextSecondary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 19
            };
            textStack.Children.Add(_bodyText);
            textStack.Children.Add(_subText);
            Grid.SetRow(textStack, 1);
            cardGrid.Children.Add(textStack);

            card.Child = cardGrid;
            Grid.SetRow(card, 1);
            root.Children.Add(card);

            var bottom = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _dontShowCheck = new CheckBox
            {
                Content = "Don't show on startup",
                IsChecked = true,
                Foreground = p.TextSecondary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_dontShowCheck, 0);
            bottom.Children.Add(_dontShowCheck);

            var dotsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            for (int i = 0; i < Steps.Length; i++)
            {
                var dot = new Ellipse
                {
                    Width = 7,
                    Height = 7,
                    Margin = new Thickness(3, 0, 3, 0)
                };
                _dots.Add(dot);
                dotsPanel.Children.Add(dot);
            }
            Grid.SetColumn(dotsPanel, 1);
            bottom.Children.Add(dotsPanel);

            var nav = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _backBtn = GoogleTheme.CreateButton("Back", ButtonStyleKind.AccentOutline, 34, 17);
            _backBtn.MinWidth = 76;
            _backBtn.Margin = new Thickness(0, 0, 8, 0);
            _backBtn.Click += delegate
            {
                if (_stepIndex > 0) { _stepIndex--; RenderStep(); }
            };

            _nextBtn = GoogleTheme.CreateButton("Next", ButtonStyleKind.PrimaryBlue, 34, 17);
            _nextBtn.MinWidth = 100;
            _nextBtn.Click += delegate
            {
                if (_stepIndex < Steps.Length - 1) { _stepIndex++; RenderStep(); }
                else { FinishAndClose(); }
            };

            nav.Children.Add(_backBtn);
            nav.Children.Add(_nextBtn);
            Grid.SetColumn(nav, 2);
            bottom.Children.Add(nav);

            Grid.SetRow(bottom, 2);
            root.Children.Add(bottom);

            Content = root;
            Closing += delegate { PersistIfChecked(); };
            RenderStep();
        }

        private void RenderStep()
        {
            ThemePalette p = GoogleTheme.Current;
            _badgeText.Text = string.Format("Quick Start · Step {0} of {1}", _stepIndex + 1, Steps.Length);
            _stepCircleText.Text = (_stepIndex + 1).ToString();
            _titleText.Text = Steps[_stepIndex][0];
            _bodyText.Text = Steps[_stepIndex][1];
            _subText.Text = Steps[_stepIndex][2];
            _backBtn.IsEnabled = _stepIndex > 0;
            _nextBtn.Content = (_stepIndex == Steps.Length - 1) ? "Get Started" : "Next";

            for (int i = 0; i < _dots.Count; i++)
            {
                _dots[i].Fill = (i == _stepIndex) ? p.Blue : p.BorderSubtle;
            }
        }

        private void PersistIfChecked()
        {
            if (_dontShowCheck.IsChecked == true)
            {
                UserConfig.SetOnboardingCompleted(true, null);
            }
        }

        private void FinishAndClose()
        {
            PersistIfChecked();
            Close();
        }
    }

    public sealed class MainWindow : Window
    {
        private readonly bool _isAdmin;
        private bool _isDark;
        private bool _busy;
        private volatile bool _cancelRequested;
        private bool _logVisible;
        private List<RunningAppInfo> _runningApps = new List<RunningAppInfo>();
        private readonly List<string> _customAdobeRoots = new List<string>();
        private readonly List<string> _fixedDrives;
        private readonly Dictionary<string, CheckBox> _extraDriveChecks = new Dictionary<string, CheckBox>();
        private List<CleanCategory> _categories;
        private readonly Dictionary<string, CategoryScanResult> _scanResults = new Dictionary<string, CategoryScanResult>();

        private readonly Dictionary<string, Border> _rowBorders = new Dictionary<string, Border>();
        private readonly Dictionary<string, CheckBox> _catChecks = new Dictionary<string, CheckBox>();
        private readonly Dictionary<string, TextBlock> _catNames = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> _catDescs = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> _catSizes = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Border> _catAdminPills = new Dictionary<string, Border>();
        private readonly List<Button> _themedButtons = new List<Button>();

        private Border _headerCard;
        private TextBlock _headerTitle;
        private Border _osPill;
        private Border _adminPill;
        private Button _starBtn;
        private Button _guideBtn;
        private Button _themeBtn;
        private TextBlock _driveLabel;
        private ProgressBar _driveBar;

        private Border _guardBanner;
        private TextBlock _guardText;
        private Button _closeAppsBtn;
        private Button _recheckBtn;

        private Border _heroCard;
        private StorageDonutControl _donut;
        private TextBlock _summaryTitleLabel;
        private TextBlock _heroHintLabel;
        private readonly List<TextBlock> _summaryGroupNames = new List<TextBlock>();
        private readonly List<TextBlock> _summaryGroupValues = new List<TextBlock>();
        private readonly List<Ellipse> _summaryGroupDots = new List<Ellipse>();
        private Button _cancelBtn;
        private Button _scanBtn;
        private Button _cleanBtn;
        private Button _logToggleBtn;

        private Border _ctrlBar;
        private TextBlock _drivesTitleLabel;
        private CheckBox _cDriveCheck;
        private CheckBox _deepWinsxsCheck;
        private Button _adobeBtn;

        private Border _listCard;
        private Border _logContainer;
        private TextBox _logBox;

        public MainWindow()
        {
            _isAdmin = Win32Helpers.IsAdmin();
            _isDark = UserConfig.IsDarkMode(null);
            GoogleTheme.SetDarkMode(_isDark);

            _fixedDrives = Win32Helpers.ListFixedDrives();
            _categories = Targets.BuildEssentialCategories(_customAdobeRoots, new string[0]);

            Title = "Universal Cache Cleaner";
            Width = 940;
            Height = 760;
            MinWidth = 840;
            MinHeight = 680;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Icon = GoogleTheme.LoadAppIcon();
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            BuildUi();
            ApplyTheme();
            RefreshDriveUsage();
            RefreshBgGuard();

            Loaded += delegate
            {
                if (!UserConfig.IsOnboardingCompleted(null))
                {
                    var dlg = new OnboardingWindow(this);
                    dlg.ShowDialog();
                }
            };
        }

        private Button TrackButton(Button btn)
        {
            _themedButtons.Add(btn);
            return btn;
        }

        private void BuildUi()
        {
            var root = new Grid { Margin = new Thickness(16, 12, 16, 12) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Guard
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Speed Test Hero Gauge Card
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Drives & Mode bar
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 4: Categories
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 5: Collapsible Log

            // 0. Header card
            _headerCard = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };
            var hdrDock = new DockPanel();

            var leftHdr = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _headerTitle = new TextBlock
            {
                Text = "Universal Cache Cleaner",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            leftHdr.Children.Add(_headerTitle);
            _osPill = GoogleTheme.CreatePill(Win32Helpers.GetWindowsVersionLabel(), GoogleTheme.Current.BlueSoft, GoogleTheme.Current.BlueText);
            _osPill.Margin = new Thickness(10, 0, 0, 0);
            leftHdr.Children.Add(_osPill);
            DockPanel.SetDock(leftHdr, Dock.Left);
            hdrDock.Children.Add(leftHdr);

            var rightHdr = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var driveStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            _driveLabel = new TextBlock
            {
                Text = "C:\\ --",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            _driveBar = new ProgressBar
            {
                Width = 125,
                Height = 5,
                Margin = new Thickness(0, 3, 0, 0),
                BorderThickness = new Thickness(0)
            };
            driveStack.Children.Add(_driveLabel);
            driveStack.Children.Add(_driveBar);
            rightHdr.Children.Add(driveStack);

            _adminPill = GoogleTheme.CreatePill("Administrator", GoogleTheme.Current.GreenSoft, GoogleTheme.Current.GreenText);
            _adminPill.Margin = new Thickness(0, 0, 8, 0);
            rightHdr.Children.Add(_adminPill);

            _starBtn = TrackButton(GoogleTheme.CreateButton("★ Star", ButtonStyleKind.AccentOutline, 28, 14));
            _starBtn.Margin = new Thickness(0, 0, 8, 0);
            _starBtn.Click += delegate { ShareHelpers.OpenUrl(ShareHelpers.GitHubRepoUrl); };
            rightHdr.Children.Add(_starBtn);

            _guideBtn = TrackButton(GoogleTheme.CreateButton("? Guide", ButtonStyleKind.SecondaryOutline, 28, 14));
            _guideBtn.Margin = new Thickness(0, 0, 8, 0);
            _guideBtn.Click += delegate { new OnboardingWindow(this).ShowDialog(); };
            rightHdr.Children.Add(_guideBtn);

            _themeBtn = TrackButton(GoogleTheme.CreateButton(_isDark ? "☀ Light" : "🌙 Dark", ButtonStyleKind.SecondaryOutline, 28, 14));
            _themeBtn.Padding = new Thickness(12, 0, 12, 0);
            _themeBtn.Click += delegate { ToggleTheme(); };
            rightHdr.Children.Add(_themeBtn);

            DockPanel.SetDock(rightHdr, Dock.Right);
            hdrDock.Children.Add(rightHdr);
            _headerCard.Child = hdrDock;
            Grid.SetRow(_headerCard, 0);
            root.Children.Add(_headerCard);

            // 1. Background App Guard banner
            _guardBanner = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 8)
            };
            var guardGrid = new Grid();
            guardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            guardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _guardText = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_guardText, 0);
            guardGrid.Children.Add(_guardText);

            var guardBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            _closeAppsBtn = TrackButton(GoogleTheme.CreateButton("Close Apps", ButtonStyleKind.DangerRed, 26, 13));
            _closeAppsBtn.Margin = new Thickness(8, 0, 6, 0);
            _closeAppsBtn.Click += OnCloseBgApps;

            _recheckBtn = TrackButton(GoogleTheme.CreateButton("Recheck", ButtonStyleKind.SecondaryOutline, 26, 13));
            _recheckBtn.Click += delegate { RefreshBgGuard(); };

            guardBtns.Children.Add(_closeAppsBtn);
            guardBtns.Children.Add(_recheckBtn);
            Grid.SetColumn(guardBtns, 1);
            guardGrid.Children.Add(guardBtns);
            _guardBanner.Child = guardGrid;
            Grid.SetRow(_guardBanner, 1);
            root.Children.Add(_guardBanner);

            // 2. Option 2 Hero Card: 360° Storage Donut Ring + Storage Cleanup Summary
            _heroCard = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22, 16, 22, 16),
                Margin = new Thickness(0, 0, 0, 8)
            };
            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _donut = new StorageDonutControl();
            _donut.Margin = new Thickness(6, 0, 28, 0);
            Grid.SetColumn(_donut, 0);
            heroGrid.Children.Add(_donut);

            var rightCol = new Grid();
            rightCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rightCol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var summaryHdr = new StackPanel { Margin = new Thickness(0, 2, 0, 12) };
            _summaryTitleLabel = new TextBlock
            {
                Text = "Storage Cleanup Summary",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 18,
                FontWeight = FontWeights.SemiBold
            };
            _heroHintLabel = new TextBlock
            {
                Text = "Only pure caches, previews, and temp files selected",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Margin = new Thickness(0, 2, 0, 0)
            };
            summaryHdr.Children.Add(_summaryTitleLabel);
            summaryHdr.Children.Add(_heroHintLabel);
            Grid.SetRow(summaryHdr, 0);
            rightCol.Children.Add(summaryHdr);

            var legendStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            string[] groupTitles = new string[]
            {
                "Browser Caches",
                "Adobe Previews & Media",
                "GPU Shader & NVIDIA Old Drivers",
                "Windows Temp & Update Cache",
                "Thumbnails, Crash Dumps & Bin"
            };
            for (int i = 0; i < groupTitles.Length; i++)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 7) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var dot = new Ellipse
                {
                    Width = 10,
                    Height = 10,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                _summaryGroupDots.Add(dot);
                Grid.SetColumn(dot, 0);
                row.Children.Add(dot);

                var nameTxt = new TextBlock
                {
                    Text = groupTitles[i],
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 12.5,
                    VerticalAlignment = VerticalAlignment.Center
                };
                _summaryGroupNames.Add(nameTxt);
                Grid.SetColumn(nameTxt, 1);
                row.Children.Add(nameTxt);

                var valTxt = new TextBlock
                {
                    Text = "—",
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center
                };
                _summaryGroupValues.Add(valTxt);
                Grid.SetColumn(valTxt, 2);
                row.Children.Add(valTxt);

                legendStack.Children.Add(row);
            }
            Grid.SetRow(legendStack, 1);
            rightCol.Children.Add(legendStack);

            var pillBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };
            _logToggleBtn = TrackButton(GoogleTheme.CreateButton("Show Log", ButtonStyleKind.AccentOutline, 36, 18));
            _logToggleBtn.Margin = new Thickness(0, 0, 8, 0);
            _logToggleBtn.Click += delegate { ToggleLog(); };

            _cancelBtn = TrackButton(GoogleTheme.CreateButton("Cancel", ButtonStyleKind.AccentOutline, 36, 18));
            _cancelBtn.MinWidth = 104;
            _cancelBtn.Margin = new Thickness(0, 0, 8, 0);
            _cancelBtn.Visibility = Visibility.Collapsed;
            _cancelBtn.Click += delegate { _cancelRequested = true; };

            _scanBtn = TrackButton(GoogleTheme.CreateButton("Scan Now", ButtonStyleKind.PrimaryBlue, 36, 18));
            _scanBtn.MinWidth = 122;
            _scanBtn.Margin = new Thickness(0, 0, 8, 0);
            _scanBtn.Click += OnScan;

            _cleanBtn = TrackButton(GoogleTheme.CreateButton("Clean Now", ButtonStyleKind.PrimaryBlue, 36, 18));
            _cleanBtn.MinWidth = 132;
            _cleanBtn.IsEnabled = false;
            _cleanBtn.Click += OnClean;

            pillBtns.Children.Add(_logToggleBtn);
            pillBtns.Children.Add(_cancelBtn);
            pillBtns.Children.Add(_scanBtn);
            pillBtns.Children.Add(_cleanBtn);
            Grid.SetRow(pillBtns, 2);
            rightCol.Children.Add(pillBtns);

            Grid.SetColumn(rightCol, 1);
            heroGrid.Children.Add(rightCol);

            _heroCard.Child = heroGrid;
            Grid.SetRow(_heroCard, 2);
            root.Children.Add(_heroCard);

            // 3. Drives & Mode bar
            _ctrlBar = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 6, 10, 6),
                Margin = new Thickness(0, 0, 0, 8)
            };
            var ctrlGrid = new Grid();
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var drivesPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _drivesTitleLabel = new TextBlock
            {
                Text = "Drives:",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            drivesPanel.Children.Add(_drivesTitleLabel);

            _cDriveCheck = new CheckBox
            {
                Content = @"C:\",
                IsChecked = true,
                IsEnabled = false,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            drivesPanel.Children.Add(_cDriveCheck);

            foreach (string drv in _fixedDrives)
            {
                if (drv.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) continue;
                string label = drv;
                try
                {
                    long freeGb = new DriveInfo(drv).AvailableFreeSpace / (1024L * 1024L * 1024L);
                    label = string.Format("{0} ({1} GB free)", drv, freeGb);
                }
                catch
                {
                }
                var chk = new CheckBox
                {
                    Content = label,
                    IsChecked = false,
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                chk.Click += delegate { OnDriveSelectionChanged(); };
                _extraDriveChecks[drv] = chk;
                drivesPanel.Children.Add(chk);
            }
            Grid.SetColumn(drivesPanel, 0);
            ctrlGrid.Children.Add(drivesPanel);

            var ctrlRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            _deepWinsxsCheck = new CheckBox
            {
                Content = "Deep WinSxS (~1m)",
                IsChecked = false,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _deepWinsxsCheck.Click += delegate { OnDeepWinsxsToggled(); };
            ctrlRight.Children.Add(_deepWinsxsCheck);

            _adobeBtn = TrackButton(GoogleTheme.CreateButton("+ Premiere Folder", ButtonStyleKind.AccentOutline, 26, 13));
            _adobeBtn.Click += OnAddAdobeRoot;
            ctrlRight.Children.Add(_adobeBtn);

            Grid.SetColumn(ctrlRight, 1);
            ctrlGrid.Children.Add(ctrlRight);
            _ctrlBar.Child = ctrlGrid;
            Grid.SetRow(_ctrlBar, 3);
            root.Children.Add(_ctrlBar);

            // 4. Category List Card
            _listCard = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 0, 0)
            };
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var rowsPanel = new StackPanel();
            BuildCategoryRowsOnce(rowsPanel);
            scroll.Content = rowsPanel;
            _listCard.Child = scroll;
            Grid.SetRow(_listCard, 4);
            root.Children.Add(_listCard);

            // 5. Collapsible Log Container
            _logBox = new TextBox
            {
                IsReadOnly = true,
                Height = 90,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                BorderThickness = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.Wrap
            };
            _logContainer = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(6),
                Visibility = Visibility.Collapsed,
                Child = _logBox
            };
            Grid.SetRow(_logContainer, 5);
            root.Children.Add(_logContainer);

            Content = root;
        }

        private void BuildCategoryRowsOnce(StackPanel parent)
        {
            for (int i = 0; i < _categories.Count; i++)
            {
                CleanCategory cat = _categories[i];
                string cid = cat.Id;

                var rowBorder = new Border
                {
                    BorderThickness = new Thickness(0, 0, 0, i < _categories.Count - 1 ? 1 : 0),
                    Padding = new Thickness(12, 7, 12, 7)
                };
                rowBorder.MouseEnter += delegate { rowBorder.Background = GoogleTheme.Current.BgHover; };
                rowBorder.MouseLeave += delegate { rowBorder.Background = GoogleTheme.Current.BgSurface; };
                _rowBorders[cid] = rowBorder;

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var chk = new CheckBox
                {
                    IsChecked = cat.SelectedByDefault,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 12, 0)
                };
                chk.Click += delegate { OnCategoryToggled(cid); };
                _catChecks[cid] = chk;
                Grid.SetColumn(chk, 0);
                rowGrid.Children.Add(chk);

                var centerStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var topLine = new StackPanel { Orientation = Orientation.Horizontal };
                var nameLbl = new TextBlock
                {
                    Text = cat.Name,
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold
                };
                _catNames[cid] = nameLbl;
                topLine.Children.Add(nameLbl);

                if (cat.RequiresAdmin)
                {
                    Border pill = GoogleTheme.CreatePill("Admin", GoogleTheme.Current.BlueSoft, GoogleTheme.Current.BlueText);
                    pill.Margin = new Thickness(8, 0, 0, 0);
                    _catAdminPills[cid] = pill;
                    topLine.Children.Add(pill);
                }

                var descLbl = new TextBlock
                {
                    Text = cat.Description,
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 11,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 1, 0, 0)
                };
                _catDescs[cid] = descLbl;
                centerStack.Children.Add(topLine);
                centerStack.Children.Add(descLbl);
                Grid.SetColumn(centerStack, 1);
                rowGrid.Children.Add(centerStack);

                var rightStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right
                };

                var sizeLbl = new TextBlock
                {
                    Text = "--",
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 0, 10, 0)
                };
                _catSizes[cid] = sizeLbl;
                rightStack.Children.Add(sizeLbl);

                Button pathsBtn = TrackButton(GoogleTheme.CreateButton("Paths", ButtonStyleKind.SecondaryOutline, 24, 12));
                pathsBtn.Padding = new Thickness(10, 0, 10, 0);
                pathsBtn.Click += delegate { ShowPathsModal(cid); };
                rightStack.Children.Add(pathsBtn);

                Grid.SetColumn(rightStack, 2);
                rowGrid.Children.Add(rightStack);

                rowBorder.Child = rowGrid;
                parent.Children.Add(rowBorder);
            }
        }

        private void ToggleTheme()
        {
            _isDark = !_isDark;
            GoogleTheme.SetDarkMode(_isDark);
            UserConfig.SetDarkMode(_isDark, null);
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            ThemePalette p = GoogleTheme.Current;

            Background = p.BgCanvas;
            _headerCard.Background = p.BgSurface;
            _headerCard.BorderBrush = p.BorderSubtle;
            _headerTitle.Foreground = p.TextPrimary;

            _osPill.Background = p.BlueSoft;
            ((TextBlock)_osPill.Child).Foreground = p.BlueText;

            _adminPill.Background = p.GreenSoft;
            ((TextBlock)_adminPill.Child).Foreground = p.GreenText;

            _themeBtn.Content = _isDark ? "☀ Light" : "🌙 Dark";
            _driveLabel.Foreground = p.TextSecondary;
            _driveBar.Foreground = p.Blue;
            _driveBar.Background = p.DisabledBg;

            _heroCard.Background = p.BgSurface;
            _heroCard.BorderBrush = p.BorderSubtle;
            _summaryTitleLabel.Foreground = p.TextPrimary;
            _heroHintLabel.Foreground = p.TextSecondary;
            SolidColorBrush[] dotColors = GetSummaryGroupColors(p);
            for (int i = 0; i < _summaryGroupDots.Count; i++)
            {
                _summaryGroupDots[i].Fill = dotColors[i];
                _summaryGroupNames[i].Foreground = p.TextPrimary;
                _summaryGroupValues[i].Foreground = p.TextPrimary;
            }
            _donut.ApplyTheme();

            _ctrlBar.Background = p.BgSurface;
            _ctrlBar.BorderBrush = p.BorderSubtle;
            _drivesTitleLabel.Foreground = p.TextPrimary;
            _cDriveCheck.Foreground = p.TextSecondary;
            foreach (CheckBox chk in _extraDriveChecks.Values)
            {
                chk.Foreground = p.TextPrimary;
            }
            _deepWinsxsCheck.Foreground = p.TextSecondary;

            _listCard.Background = p.BgSurface;
            _listCard.BorderBrush = p.BorderSubtle;

            foreach (KeyValuePair<string, Border> kv in _rowBorders)
            {
                kv.Value.Background = p.BgSurface;
                kv.Value.BorderBrush = p.BorderSubtle;
            }
            foreach (TextBlock lbl in _catNames.Values) lbl.Foreground = p.TextPrimary;
            foreach (TextBlock lbl in _catDescs.Values) lbl.Foreground = p.TextSecondary;
            foreach (Border pill in _catAdminPills.Values)
            {
                pill.Background = p.BlueSoft;
                ((TextBlock)pill.Child).Foreground = p.BlueText;
            }

            _logContainer.Background = p.BgSurface;
            _logContainer.BorderBrush = p.BorderSubtle;
            _logBox.Background = p.BgSurface;
            _logBox.Foreground = p.TextPrimary;

            foreach (Button btn in _themedButtons)
            {
                GoogleTheme.ApplyButtonStyle(btn);
            }

            UpdateGuardColors();
            UpdateScanResultColors();
        }

        private void UpdateGuardColors()
        {
            ThemePalette p = GoogleTheme.Current;
            if (_runningApps.Count > 0)
            {
                _guardBanner.Background = p.AmberSoft;
                _guardBanner.BorderBrush = p.AmberBorder;
                _guardText.Foreground = p.AmberText;
            }
            else
            {
                _guardBanner.Background = p.GreenSoft;
                _guardBanner.BorderBrush = p.GreenBorder;
                _guardText.Foreground = p.GreenText;
            }
        }

        private void UpdateScanResultColors()
        {
            ThemePalette p = GoogleTheme.Current;
            foreach (KeyValuePair<string, TextBlock> kv in _catSizes)
            {
                string cid = kv.Key;
                TextBlock lbl = kv.Value;
                if (!_scanResults.ContainsKey(cid))
                {
                    lbl.Foreground = (lbl.Text == "Quick Mode" || lbl.Text == "Ready") ? p.TextSecondary : p.BlueText;
                    continue;
                }
                CategoryScanResult res = _scanResults[cid];
                if (cid == "windows_update_cleanup" && _deepWinsxsCheck.IsChecked != true)
                {
                    lbl.Foreground = p.TextSecondary;
                }
                else
                {
                    lbl.Foreground = res.TotalBytes > 0 ? p.BlueText : p.TextSecondary;
                }
            }
        }

        private void ToggleLog()
        {
            _logVisible = !_logVisible;
            _logContainer.Visibility = _logVisible ? Visibility.Visible : Visibility.Collapsed;
            _logToggleBtn.Content = _logVisible ? "Hide Log" : "Show Log";
        }

        private void OnCategoryToggled(string cid)
        {
            if (cid == "windows_update_cleanup" && _catChecks.ContainsKey(cid))
            {
                _deepWinsxsCheck.IsChecked = _catChecks[cid].IsChecked;
            }
            UpdateTotalLabel(null);
            RefreshBgGuard();
        }

        private void OnDeepWinsxsToggled()
        {
            bool enabled = (_deepWinsxsCheck.IsChecked == true);
            if (_catChecks.ContainsKey("windows_update_cleanup"))
            {
                _catChecks["windows_update_cleanup"].IsChecked = enabled;
            }
            _scanResults.Remove("windows_update_cleanup");
            if (_catSizes.ContainsKey("windows_update_cleanup"))
            {
                _catSizes["windows_update_cleanup"].Text = enabled ? "Ready" : "Quick Mode";
                _catSizes["windows_update_cleanup"].Foreground = GoogleTheme.Current.TextSecondary;
            }
            UpdateTotalLabel(null);
        }

        private List<string> SelectedExtraDrives()
        {
            var list = new List<string>();
            foreach (KeyValuePair<string, CheckBox> kv in _extraDriveChecks)
            {
                if (kv.Value.IsChecked == true) list.Add(kv.Key);
            }
            return list;
        }

        private void OnDriveSelectionChanged()
        {
            _scanResults.Clear();
            foreach (TextBlock lbl in _catSizes.Values)
            {
                lbl.Text = "--";
                lbl.Foreground = GoogleTheme.Current.BlueText;
            }
            UpdateTotalLabel(null);
        }

        private void RefreshDriveUsage()
        {
            try
            {
                var di = new DriveInfo("C");
                double totalGb = di.TotalSize / (1024.0 * 1024.0 * 1024.0);
                double freeGb = di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                double usedRatio = di.TotalSize > 0 ? (double)(di.TotalSize - di.AvailableFreeSpace) / di.TotalSize : 0.0;
                _driveLabel.Text = string.Format("C:\\ {0:0.0} GB free / {1:0} GB", freeGb, totalGb);
                _driveBar.Value = usedRatio * 100.0;
            }
            catch
            {
                _driveLabel.Text = "C:\\ --";
            }
        }

        private List<CleanCategory> GetSelectedCategories()
        {
            var selected = new List<CleanCategory>();
            foreach (CleanCategory c in _categories)
            {
                if (_catChecks.ContainsKey(c.Id) && _catChecks[c.Id].IsChecked == true)
                {
                    selected.Add(c);
                }
            }
            return selected;
        }

        private void RefreshBgGuard()
        {
            List<CleanCategory> selected = GetSelectedCategories();
            _runningApps = ProcessGuard.DetectRelevantRunningApps(selected, null);
            if (_runningApps.Count > 0)
            {
                var parts = new List<string>();
                foreach (RunningAppInfo a in _runningApps)
                {
                    parts.Add(a.InstanceCount > 1 ? string.Format("{0} ({1})", a.DisplayName, a.InstanceCount) : a.DisplayName);
                }
                _guardText.Text = "Open apps detected (close for full cleanup): " + string.Join(", ", parts.ToArray());
                _closeAppsBtn.Visibility = Visibility.Visible;
            }
            else
            {
                _guardText.Text = "All clear — ready for full cleanup";
                _closeAppsBtn.Visibility = Visibility.Collapsed;
            }
            if (!_busy)
            {
                _scanBtn.IsEnabled = true;
                UpdateCleanButtonState();
            }
            UpdateGuardColors();
        }

        private void OnCloseBgApps(object sender, RoutedEventArgs e)
        {
            if (_runningApps.Count == 0) return;
            var sb = new StringBuilder("Send a graceful close signal to:\n\n");
            foreach (RunningAppInfo a in _runningApps)
            {
                sb.AppendLine("• " + a.DisplayName);
            }
            sb.Append("\nSave any open work before continuing.");

            if (MessageBox.Show(this, sb.ToString(), "Close Running Apps", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            foreach (string err in ProcessGuard.CloseMonitoredAppsGracefully(_runningApps))
            {
                AppendLog("Close note: " + err);
            }
            var t = new Thread(delegate()
            {
                Thread.Sleep(850);
                Dispatcher.BeginInvoke(new Action(RefreshBgGuard));
            });
            t.IsBackground = true;
            t.Start();
        }

        private void OnAddAdobeRoot(object sender, RoutedEventArgs e)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = "Select Premiere Pro Project Folder";
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedPath))
                {
                    if (!_customAdobeRoots.Contains(dlg.SelectedPath))
                    {
                        _customAdobeRoots.Add(dlg.SelectedPath);
                        _adobeBtn.Content = string.Format("+ Premiere ({0})", _customAdobeRoots.Count);
                        AppendLog("Added Premiere project folder: " + dlg.SelectedPath);
                        OnDriveSelectionChanged();
                    }
                }
            }
        }

        private void SetBusyState(bool busy)
        {
            _busy = busy;
            _scanBtn.IsEnabled = !busy;
            _scanBtn.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
            _cleanBtn.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
            _cancelBtn.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            if (!busy) UpdateCleanButtonState();
        }

        private static SolidColorBrush[] GetSummaryGroupColors(ThemePalette p)
        {
            return new SolidColorBrush[]
            {
                p.Blue,
                p.PurpleArc,
                p.Green,
                GoogleTheme.Brush("#F29900"),
                p.Red
            };
        }

        private void OnScan(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            RefreshBgGuard();

            List<string> extraDrives = SelectedExtraDrives();
            var customRoots = new List<string>(_customAdobeRoots);
            bool includeDism = (_deepWinsxsCheck.IsChecked == true);

            _cancelRequested = false;
            _gaugeLastLiveBytes = 0;
            SetBusyState(true);
            _heroHintLabel.Text = "Scanning selected drives...";
            _donut.SetActive("scanning", 0, "scanning...");

            var t = new Thread(delegate()
            {
                var sw = Stopwatch.StartNew();
                List<CleanCategory> cats = Targets.BuildEssentialCategories(customRoots, extraDrives);
                List<CategoryScanResult> results = ScannerAndEngine.ScanCategories(
                    cats,
                    includeDism,
                    delegate(string msg, int done, int tot)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate()
                        {
                            _heroHintLabel.Text = msg;
                            _donut.SetActive("scanning", _gaugeLastLiveBytes, "scanning...");
                        }));
                    },
                    delegate(long liveBytes)
                    {
                        _gaugeLastLiveBytes = liveBytes;
                    },
                    delegate { return _cancelRequested; });
                sw.Stop();
                double elapsed = sw.Elapsed.TotalSeconds;
                Dispatcher.BeginInvoke(new Action(delegate() { OnScanFinished(cats, results, elapsed); }));
            });
            t.IsBackground = true;
            t.Start();
        }

        private long _gaugeLastLiveBytes;

        private void OnScanFinished(List<CleanCategory> cats, List<CategoryScanResult> results, double elapsed)
        {
            _gaugeLastLiveBytes = 0;
            SetBusyState(false);

            if (_cancelRequested)
            {
                _heroHintLabel.Text = "Scan cancelled.";
                _donut.SetReady();
                AppendLog("Scan cancelled by user.");
                return;
            }

            _categories = cats;
            _scanResults.Clear();
            foreach (CategoryScanResult res in results)
            {
                _scanResults[res.Category.Id] = res;
            }

            foreach (CategoryScanResult res in results)
            {
                string cid = res.Category.Id;
                if (_catNames.ContainsKey(cid)) _catNames[cid].Text = res.Category.Name;
                if (_catDescs.ContainsKey(cid)) _catDescs[cid].Text = res.Category.Description;
                if (_catSizes.ContainsKey(cid))
                {
                    TextBlock lbl = _catSizes[cid];
                    if (cid == "windows_update_cleanup" && _deepWinsxsCheck.IsChecked != true)
                    {
                        lbl.Text = "Quick Mode";
                    }
                    else if (cid == "windows_update_cleanup" && !Win32Helpers.SupportsDismComponentCleanup())
                    {
                        lbl.Text = "Win 8/10/11 only";
                    }
                    else if (cid == "windows_update_cleanup")
                    {
                        lbl.Text = string.Format("{0} ({1} pkg)", GoogleTheme.FormatBytes(res.TotalBytes), res.TotalFiles);
                    }
                    else
                    {
                        lbl.Text = string.Format("{0} ({1:N0})", GoogleTheme.FormatBytes(res.TotalBytes), res.TotalFiles);
                    }
                }
            }

            if (SelectedExtraDrives().Count > 0 && _catChecks.ContainsKey("other_drives"))
            {
                _catChecks["other_drives"].IsChecked = true;
            }

            UpdateScanResultColors();
            _scanBtn.Content = "Scan Again";
            _scanBtn.Tag = ButtonStyleKind.AccentOutline;
            GoogleTheme.ApplyButtonStyle(_scanBtn);
            _heroHintLabel.Text = string.Format("Scanned in {0:0.00}s · Select categories below and click Clean Now", elapsed);
            AppendLog(string.Format("Scan finished in {0:0.00}s.", elapsed));
            UpdateTotalLabel(elapsed);
            RefreshBgGuard();
        }

        private void UpdateTotalLabel(double? elapsed)
        {
            if (_scanResults.Count == 0)
            {
                foreach (TextBlock vt in _summaryGroupValues) vt.Text = "—";
                _donut.SetReady();
                _scanBtn.Tag = ButtonStyleKind.PrimaryBlue;
                _scanBtn.Content = "Scan Now";
                GoogleTheme.ApplyButtonStyle(_scanBtn);
                UpdateCleanButtonState();
                return;
            }

            long[] groupBytes = new long[5];
            foreach (KeyValuePair<string, CheckBox> kv in _catChecks)
            {
                if (kv.Value.IsChecked != true || !_scanResults.ContainsKey(kv.Key)) continue;
                long b = _scanResults[kv.Key].TotalBytes;
                if (kv.Key == "browser_caches") groupBytes[0] += b;
                else if (kv.Key == "adobe_previews" || kv.Key == "other_drives") groupBytes[1] += b;
                else if (kv.Key == "gpu_nvidia_caches") groupBytes[2] += b;
                else if (kv.Key == "windows_temp" || kv.Key == "windows_update" || kv.Key == "windows_update_cleanup") groupBytes[3] += b;
                else groupBytes[4] += b;
            }

            ThemePalette p = GoogleTheme.Current;
            SolidColorBrush[] colors = GetSummaryGroupColors(p);
            var segments = new List<DonutSegmentData>();
            long total = 0;

            for (int i = 0; i < 5; i++)
            {
                total += groupBytes[i];
                if (i < _summaryGroupValues.Count)
                {
                    _summaryGroupValues[i].Text = groupBytes[i] > 0 ? GoogleTheme.FormatBytes(groupBytes[i]) : "0 MB";
                }
                segments.Add(new DonutSegmentData
                {
                    Label = i < _summaryGroupNames.Count ? _summaryGroupNames[i].Text : "",
                    Bytes = groupBytes[i],
                    Color = colors[i]
                });
            }

            _donut.SetScannedSegments(segments, total);
            UpdateCleanButtonState();
        }

        private void UpdateCleanButtonState()
        {
            if (_busy || _scanResults.Count == 0)
            {
                _cleanBtn.IsEnabled = false;
                return;
            }
            bool any = false;
            foreach (CheckBox chk in _catChecks.Values)
            {
                if (chk.IsChecked == true) { any = true; break; }
            }
            _cleanBtn.IsEnabled = any;
        }

        private void OnClean(object sender, RoutedEventArgs e)
        {
            if (_busy) return;
            List<CleanCategory> selected = GetSelectedCategories();
            if (selected.Count == 0) return;

            RefreshBgGuard();
            bool enforceBgGuard = true;

            if (_runningApps.Count > 0)
            {
                var dlg = new RunningAppsPromptDialog(this, _runningApps);
                dlg.ShowDialog();

                if (dlg.Choice == RunningAppsChoice.Cancel)
                {
                    return;
                }
                if (dlg.Choice == RunningAppsChoice.CloseAppsAndClean)
                {
                    foreach (string err in ProcessGuard.CloseMonitoredAppsGracefully(_runningApps))
                    {
                        AppendLog("Close note: " + err);
                    }
                    Thread.Sleep(900);
                    RefreshBgGuard();
                    if (_runningApps.Count > 0)
                    {
                        MessageBox.Show(
                            this,
                            "Some apps did not close automatically (they may have unsaved prompts). Please close them and try again, or choose 'Skip & Continue'.",
                            "Apps Still Open",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        return;
                    }
                }
                else if (dlg.Choice == RunningAppsChoice.SkipAndContinue)
                {
                    enforceBgGuard = false;
                    AppendLog("Continuing cleanup while skipping locked files in open apps...");
                }
            }
            else
            {
                long estBytes = 0;
                foreach (CleanCategory c in selected)
                {
                    if (_scanResults.ContainsKey(c.Id)) estBytes += _scanResults[c.Id].TotalBytes;
                }
                string prompt = string.Format(
                    "Clean {0} selected categories (~{1})?\n\nOnly disposable cache, temp, and preview files will be removed.",
                    selected.Count, GoogleTheme.FormatBytes(estBytes));
                if (MessageBox.Show(this, prompt, "Confirm Cleanup", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            StartCleanWorker(selected, enforceBgGuard);
        }

        private void StartCleanWorker(List<CleanCategory> selected, bool enforceBgGuard)
        {
            _cancelRequested = false;
            _gaugeLastLiveBytes = 0;
            SetBusyState(true);
            _heroHintLabel.Text = "Cleaning selected caches...";
            _donut.SetActive("cleaning", 0, "cleaning...");

            var t = new Thread(delegate()
            {
                CleanRunSummary summary = ScannerAndEngine.CleanCategories(
                    selected,
                    enforceBgGuard,
                    delegate(string msg, int done, int tot)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate()
                        {
                            _heroHintLabel.Text = msg;
                            _donut.SetActive("cleaning", _gaugeLastLiveBytes, "cleaning...");
                        }));
                    },
                    delegate(string line)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate() { AppendLog(line); }));
                    },
                    null,
                    delegate(long liveFreed)
                    {
                        _gaugeLastLiveBytes = liveFreed;
                    },
                    delegate { return _cancelRequested; });
                Dispatcher.BeginInvoke(new Action(delegate() { OnCleanFinished(summary); }));
            });
            t.IsBackground = true;
            t.Start();
        }

        private void OnCleanFinished(CleanRunSummary summary)
        {
            _gaugeLastLiveBytes = 0;
            SetBusyState(false);
            RefreshDriveUsage();

            if (summary.BlockedByRunningApps.Count > 0)
            {
                _heroHintLabel.Text = "Cleanup paused: close running apps and try again.";
                UpdateTotalLabel(null);
                RefreshBgGuard();
                return;
            }

            string freedStr = GoogleTheme.FormatBytes(summary.TotalBytesFreed);
            string statusMsg = string.Format(
                "Freed {0} in {1:0.00}s ({2:N0} files deleted, {3:N0} locked skipped)",
                freedStr,
                summary.ElapsedSeconds,
                summary.TotalFilesDeleted,
                summary.TotalSkippedLocked);

            _heroHintLabel.Text = statusMsg;
            _donut.SetCleaned(summary.TotalBytesFreed);
            AppendLog(statusMsg);

            foreach (CategoryScanResult res in _scanResults.Values)
            {
                foreach (CleanCategoryResult cr in summary.CategoryResults)
                {
                    if (cr.CategoryId == res.Category.Id)
                    {
                        res.TotalBytes = Math.Max(0, res.TotalBytes - cr.BytesFreed);
                        if (_catSizes.ContainsKey(cr.CategoryId))
                        {
                            _catSizes[cr.CategoryId].Text = GoogleTheme.FormatBytes(res.TotalBytes);
                        }
                    }
                }
            }
            UpdateScanResultColors();
            RefreshBgGuard();

            var doneDlg = new CleanCompleteDialog(this, summary);
            doneDlg.ShowDialog();
        }

        private void AppendLog(string line)
        {
            _logBox.AppendText(line + Environment.NewLine);
            _logBox.ScrollToEnd();
        }

        private void ShowPathsModal(string cid)
        {
            CleanCategory cat = null;
            foreach (CleanCategory c in _categories)
            {
                if (c.Id == cid) { cat = c; break; }
            }
            if (cat == null) return;

            var sb = new StringBuilder();
            if (_scanResults.ContainsKey(cid))
            {
                foreach (TargetScanStats s in _scanResults[cid].TargetStats)
                {
                    sb.AppendLine(string.Format("{0,-8} | {1,10} | {2,7} files | {3,-5} | {4}",
                        s.Exists ? "EXISTS" : "MISSING",
                        GoogleTheme.FormatBytes(s.BytesReclaimable),
                        s.FileCount,
                        s.Spec.RequiresAdmin ? "ADMIN" : "USER",
                        s.Spec.Path));
                }
            }
            else
            {
                foreach (TargetSpec t in cat.Targets)
                {
                    sb.AppendLine(string.Format("{0,-5} | {1} ({2})",
                        t.RequiresAdmin ? "ADMIN" : "USER",
                        t.Path,
                        t.Description));
                }
            }

            ThemePalette p = GoogleTheme.Current;
            var win = new Window
            {
                Owner = this,
                Title = "Target Paths — " + cat.Name,
                Width = 760,
                Height = 380,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = p.BgCanvas,
                Icon = GoogleTheme.LoadAppIcon()
            };
            var card = new Border
            {
                Background = p.BgSurface,
                BorderBrush = p.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(14),
                Padding = new Thickness(8)
            };
            card.Child = new TextBox
            {
                IsReadOnly = true,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                Foreground = p.TextPrimary,
                Background = p.BgSurface,
                BorderThickness = new Thickness(0),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Text = sb.Length > 0 ? sb.ToString() : "No matching targets discovered."
            };
            win.Content = card;
            win.ShowDialog();
        }
    }
}
