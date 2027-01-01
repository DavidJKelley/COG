// Copyright (c) 2026 iEmbodied.ai
//
// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace CogExplorer.Theming;

/// <summary>
/// The moving picture of NeonLoader, drawn on a thread of its own. Over a starting window: falling code, a turning reactor,
/// the app's name and what is being loaded. Over a window that works: a small panel that says what runs and for how long.
/// When Windows shows no animations, it stands still and only its text changes. The window's thread calls the internal members; they hand over
/// to the picture's thread, which does the rest and never waits for the window.
/// </summary>
internal sealed class NeonScene : IDisposable
{
    #region The thread

    private static readonly Lazy<Dispatcher> Painter = new(StartPainter);

    /// <summary>Starts the thread that all pictures are drawn on. It ends with the program.</summary>
    private static Dispatcher StartPainter()
    {
        TaskCompletionSource<Dispatcher> ready = new();
        Thread thread = new(() =>
        {
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        }) { IsBackground = true, Name = "Loading screen" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.Result;
    }

    #endregion

    #region Colors and fonts

    // Helm.xaml's colors: its brushes belong to the window's thread.
    private static readonly Color Void = Color.FromRgb(0x07, 0x09, 0x0D);
    private static readonly Color Cyan = Color.FromRgb(0x5C, 0xCF, 0xEA);
    private static readonly Color Blue = Color.FromRgb(0x3D, 0x7B, 0xFF);
    private static readonly Color Amber = Color.FromRgb(0xFF, 0xA9, 0x4D);
    private static readonly Brush Text = Paint(Color.FromRgb(0xE7, 0xEC, 0xF5));
    private static readonly Brush Dim = Paint(Color.FromRgb(0x8A, 0x94, 0xA8));
    private static readonly Brush CyanBrush = Paint(Cyan);
    private static readonly Brush AmberBrush = Paint(Amber);
    private static readonly Brush BlueGhost = Paint(Blue, 0.75);
    private static readonly Brush CyanGhost = Paint(Cyan, 0.75);
    private static readonly Brush Track = Paint(Color.FromRgb(0x1C, 0x24, 0x32));
    private static readonly Brush Veil = Paint(Void, 0.55);
    private static readonly Brush Panel = Paint(Color.FromRgb(0x0E, 0x12, 0x1A), 0.97);
    private static readonly Brush[] Rain = { Paint(Cyan, 0.05), Paint(Cyan, 0.10), Paint(Cyan, 0.17), Paint(Cyan, 0.26), Paint(Cyan, 0.5) };
    private static readonly Pen ScanPen = Line(Void, 1, 0.35);
    private static readonly Pen PanelPen = Line(Cyan, 1, 0.7);
    private static readonly Pen TickPen = Line(Cyan, 1, 0.35);
    private static readonly Typeface Mono = new(new FontFamily("Cascadia Mono, Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface Display = new(new FontFamily("Segoe UI Variable Display, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Night = Fade((Void, 0), (Color.FromRgb(0x08, 0x10, 0x1C), 0.5), (Void, 1));
    /// <summary>Lies on the code behind the lines, so that they stay easy to read.</summary>
    private static readonly Brush Shade = Paint(Void, 0.72);

    /// <summary>A brush any thread may use.</summary>
    private static Brush Paint(Color color, Double opacity = 1)
    {
        SolidColorBrush brush = new(Color.FromArgb((Byte)(opacity * 255), color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    /// <summary>A pen any thread may use.</summary>
    private static Pen Line(Color color, Double width, Double opacity)
    {
        Pen pen = new(Paint(color, opacity), width) { StartLineCap = PenLineCap.Flat, EndLineCap = PenLineCap.Flat };
        pen.Freeze();
        return pen;
    }

    /// <summary>Colors from top to bottom.</summary>
    private static Brush Fade(params (Color Color, Double At)[] stops)
    {
        LinearGradientBrush brush = new() { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        foreach ((Color color, Double at) in stops)
        {
            brush.GradientStops.Add(new GradientStop(color, at));
        }
        brush.Freeze();
        return brush;
    }

    #endregion

    #region Fields, and what the window's thread calls

    /// <summary>How many lines of what was loaded stay in sight, the running one included.</summary>
    private const Int32 KeptLines = 5;
    private const String Code = "0123456789ABCDEF<>/\\{}[]=+*#$%&";
    private readonly Dispatcher _painter = Painter.Value;
    private readonly String _title;
    private readonly Double _pixels;
    private readonly Boolean _moves;
    private readonly List<(String Text, TimeSpan At)> _lines = new();
    private readonly Dictionary<(String, Double, Brush, Boolean), FormattedText> _texts = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();
    private VisualTarget? _target;
    private DrawingVisual? _picture;
    private DispatcherTimer? _timer;
    private Size _size;
    private Boolean _isStart, _isGone;
    private String _hint = "";

    /// <summary>Creates the picture inside a visual of the window. Called on the window's thread.</summary>
    /// <param name="isSlow">True when the computer draws without a graphics card: fewer pictures a second.</param>
    internal NeonScene(HostVisual host, String title, Double pixels, Boolean moves, Boolean isSlow)
    {
        _title = title.ToUpperInvariant();
        _pixels = pixels;
        _moves = moves;
        _painter.BeginInvoke(() =>
        {
            if (_isGone)
            {
                return;
            }
            _picture = new DrawingVisual();
            _target = new VisualTarget(host) { RootVisual = _picture };
            _timer = new DispatcherTimer(DispatcherPriority.Render, _painter) { Interval = TimeSpan.FromMilliseconds(moves ? isSlow ? 66 : 33 : 1000) };
            _timer.Tick += (_, _) => Draw();
            _timer.Start();
            Draw();
        });
    }

    /// <summary>Takes the size, and whether the whole start is shown or the small panel.</summary>
    internal void Show(Boolean isStart, Size size) => _painter.BeginInvoke(() =>
    {
        _isStart = isStart;
        _size = size;
        Draw();
    });

    /// <summary>Adds a line about what is being done.</summary>
    internal void Say(String text) => _painter.BeginInvoke(() =>
    {
        if (text.Length == 0 || (_lines.Count > 0 && _lines[^1].Text == text))
        {
            return;
        }
        _lines.Add((text, _clock.Elapsed));
        if (_lines.Count > KeptLines)
        {
            _lines.RemoveAt(0);
        }
        Draw();
    });

    /// <summary>Shows a line at the bottom about what a key does.</summary>
    internal void Offer(String hint) => _painter.BeginInvoke(() =>
    {
        _hint = hint;
        Draw();
    });

    /// <summary>Stops the picture.</summary>
    public void Dispose() => _painter.BeginInvoke(() =>
    {
        _isGone = true;
        _timer?.Stop();
        _target?.Dispose();
        _target = null;
        _picture = null;
    });

    #endregion

    #region Drawing

    /// <summary>Draws the picture as it is at this moment.</summary>
    private void Draw()
    {
        if (_picture is not DrawingVisual picture)
        {
            return;
        }
        if (_texts.Count > 400)
        {
            _texts.Clear();
        }
        using DrawingContext drawing = picture.RenderOpen();
        if (_size.Width < 1 || _size.Height < 1)
        {
            return;
        }
        // 3.2 s: a moment at which the still picture looks good.
        Double time = _moves ? _clock.Elapsed.TotalSeconds : 3.2;
        drawing.PushClip(new RectangleGeometry(new Rect(_size)));
        if (_isStart)
        {
            DrawStart(drawing, time);
        }
        else
        {
            DrawWork(drawing, time);
        }
        drawing.Pop();
    }

    /// <summary>The whole window: falling code, reactor, name, lines and progress.</summary>
    private void DrawStart(DrawingContext drawing, Double time)
    {
        Double width = _size.Width, height = _size.Height, middle = width / 2;
        drawing.DrawRectangle(Night, null, new Rect(_size));
        DrawRain(drawing, time);

        // Small windows get a smaller reactor.
        Double radius = Math.Clamp(Math.Min(width * 0.12, height * 0.14), 34, 96);
        Double top = height * 0.30;
        DrawReactor(drawing, time, new Point(middle, top), radius);

        Double titleSize = Math.Clamp(width / 26, 20, 40);
        Double titleTop = top + radius * 1.45;
        DrawTitle(drawing, time, middle, titleTop, titleSize);
        Double y = titleTop + titleSize * 1.7;
        Double barWidth = Math.Min(420, width * 0.6);
        DrawBar(drawing, time, new Rect(middle - barWidth / 2, y, barWidth, 6));
        y += 22;
        drawing.DrawRectangle(Shade, null, new Rect(middle - barWidth / 2 - 12, y - 6, barWidth + 24, Math.Max(0, Math.Min(KeptLines * 20 + 12, height - y))));

        for (Int32 index = _lines.Count - 1; index >= 0 && y < height - 30; index--)
        {
            Boolean isNow = index == _lines.Count - 1;
            String line = isNow ? "> " + Typed(_lines[index], time) : "  " + _lines[index].Text;
            FormattedText text = Format(Fitting(line, barWidth, 12.5), 12.5, isNow ? CyanBrush : Dim);
            drawing.PushOpacity(isNow ? 1 : Math.Max(0.15, 0.8 - 0.18 * (_lines.Count - 1 - index)));
            drawing.DrawText(text, new Point(middle - barWidth / 2, y));
            drawing.Pop();
            y += 20;
        }
        if (_hint.Length > 0)
        {
            FormattedText hint = Format(_hint, 12, AmberBrush);
            drawing.DrawText(hint, new Point(middle - hint.Width / 2, height - 30));
        }
        DrawScan(drawing, time, new Rect(_size));
    }

    /// <summary>Code that falls behind the reactor.</summary>
    private void DrawRain(DrawingContext drawing, Double time)
    {
        const Double Step = 34, Row = 17;
        Int32 columns = (Int32)(_size.Width / Step) + 1;
        Int32 rows = (Int32)(_size.Height / Row) + 1;
        for (Int32 column = 0; column < columns; column++)
        {
            Double speed = 4 + Hash(column, 1) * 7;
            Int32 head = (Int32)(time * speed + Hash(column, 2) * 60) % (rows + 14);
            for (Int32 back = 0; back < 10; back++)
            {
                Int32 row = head - back;
                if (row < 0 || row >= rows)
                {
                    continue;
                }
                Char sign = Code[(Int32)(Hash(column * 97 + row, (Int32)(time * 2 + Hash(row, column))) * Code.Length)];
                drawing.DrawText(Format(sign.ToString(), 13, Rain[back == 0 ? 4 : Math.Max(0, 3 - back / 3)]), new Point(column * Step + 6, row * Row));
            }
        }
    }

    /// <summary>Rings that turn against each other around a core that beats.</summary>
    private void DrawReactor(DrawingContext drawing, Double time, Point center, Double radius)
    {
        Double beat = 0.5 + 0.5 * Math.Sin(time * 3.1);
        RadialGradientBrush glow = new(Color.FromArgb((Byte)(70 + 60 * beat), Cyan.R, Cyan.G, Cyan.B), Color.FromArgb(0, Cyan.R, Cyan.G, Cyan.B));
        drawing.DrawEllipse(glow, null, center, radius * 1.35, radius * 1.35);
        Double scale = radius / 80;
        Arc(drawing, center, radius, time * 50, 110, Cyan, 3 * scale);
        Arc(drawing, center, radius, time * 50 + 180, 70, Cyan, 3 * scale);
        Arc(drawing, center, radius * 0.82, -time * 85, 150, Blue, 4 * scale);
        Arc(drawing, center, radius * 0.82, -time * 85 + 200, 40, Blue, 4 * scale);
        Arc(drawing, center, radius * 0.62, time * 140, 60, Amber, 3 * scale);
        Arc(drawing, center, radius * 0.62, time * 140 + 120, 60, Amber, 3 * scale);
        Arc(drawing, center, radius * 0.62, time * 140 + 240, 60, Amber, 3 * scale);
        if (radius > 30)
        {
            for (Int32 tick = 0; tick < 48; tick++)
            {
                Double angle = tick * 7.5;
                drawing.DrawLine(TickPen, On(center, radius * 1.10, angle), On(center, radius * (tick % 4 == 0 ? 1.20 : 1.15), angle));
            }
        }
        // The core: a hexagon.
        StreamGeometry core = new();
        using (StreamGeometryContext geometry = core.Open())
        {
            Double size = radius * (0.26 + 0.05 * beat);
            geometry.BeginFigure(On(center, size, time * 30), isFilled: true, isClosed: true);
            for (Int32 corner = 1; corner < 6; corner++)
            {
                geometry.LineTo(On(center, size, time * 30 + corner * 60), isStroked: true, isSmoothJoin: false);
            }
        }
        drawing.DrawGeometry(Paint(Cyan, 0.25 + 0.4 * beat), Line(Cyan, 1.5, 1), core);
    }

    /// <summary>One arc with a wide faint one under it, which makes it glow.</summary>
    private static void Arc(DrawingContext drawing, Point center, Double radius, Double from, Double sweep, Color color, Double width)
    {
        StreamGeometry arc = new();
        using (StreamGeometryContext geometry = arc.Open())
        {
            geometry.BeginFigure(On(center, radius, from), isFilled: false, isClosed: false);
            geometry.ArcTo(On(center, radius, from + sweep), new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
        }
        drawing.DrawGeometry(null, Line(color, width * 3.2, 0.16), arc);
        drawing.DrawGeometry(null, Line(color, width, 0.95), arc);
    }

    /// <summary>The app's name; now and then its colors slip apart.</summary>
    private void DrawTitle(DrawingContext drawing, Double time, Double middle, Double top, Double size)
    {
        // Letters set apart; FormattedText has no letter spacing.
        String spaced = String.Join('\u200A', _title.ToCharArray());
        FormattedText text = Format(spaced, size, Text, isDisplay: true);
        Point at = new(middle - text.Width / 2, top);
        Boolean slips = _moves && time % 2.7 < 0.22;
        Double shift = slips ? 3 + _random.NextDouble() * 5 : 1.5;
        drawing.DrawText(Format(spaced, size, BlueGhost, isDisplay: true), new Point(at.X - shift, at.Y));
        drawing.DrawText(Format(spaced, size, CyanGhost, isDisplay: true), new Point(at.X + shift, at.Y));
        if (!slips)
        {
            drawing.DrawText(text, at);
            return;
        }
        // Three bands of the name, each pushed aside.
        for (Int32 band = 0; band < 3; band++)
        {
            Double height = text.Height / 3;
            drawing.PushClip(new RectangleGeometry(new Rect(at.X - 40, at.Y + band * height, text.Width + 80, height)));
            drawing.DrawText(text, new Point(at.X + _random.Next(-9, 10), at.Y));
            drawing.Pop();
        }
    }

    /// <summary>A bar of segments that a light runs through: how long it takes is not known.</summary>
    private void DrawBar(DrawingContext drawing, Double time, Rect bar)
    {
        const Int32 Segments = 28;
        Double step = bar.Width / Segments;
        Double head = time * 16 % (Segments + 10);
        for (Int32 index = 0; index < Segments; index++)
        {
            Rect segment = new(bar.X + index * step, bar.Y, step - 3, bar.Height);
            drawing.DrawRectangle(Track, null, segment);
            Double behind = head - index;
            if (behind is >= 0 and < 9)
            {
                drawing.PushOpacity(1 - behind / 9);
                drawing.DrawRectangle(behind < 2 ? AmberBrush : CyanBrush, null, segment);
                drawing.Pop();
            }
        }
    }

    /// <summary>The lines of an old screen, and a brighter band that runs down it.</summary>
    private void DrawScan(DrawingContext drawing, Double time, Rect area)
    {
        for (Double y = 0.5; y < area.Height; y += 4)
        {
            drawing.DrawLine(ScanPen, new Point(area.X, area.Y + y), new Point(area.Right, area.Y + y));
        }
        if (_moves)
        {
            Double at = time * 0.16 % 1.2 * area.Height;
            drawing.DrawRectangle(Rain[0], null, new Rect(area.X, area.Y + at - 60, area.Width, 60));
        }
    }

    /// <summary>The content shows through; a panel in the middle says what runs.</summary>
    private void DrawWork(DrawingContext drawing, Double time)
    {
        drawing.DrawRectangle(Veil, null, new Rect(_size));
        Double width = Math.Min(500, _size.Width - 24), height = 100;
        if (width < 120 || _size.Height < height)
        {
            return;
        }
        Rect panel = new(Math.Round((_size.Width - width) / 2) + 0.5, Math.Round((_size.Height - height) / 2) + 0.5, width, height);
        // Two corners are cut off.
        const Double Cut = 14;
        StreamGeometry outline = new();
        using (StreamGeometryContext geometry = outline.Open())
        {
            geometry.BeginFigure(new Point(panel.X + Cut, panel.Y), isFilled: true, isClosed: true);
            geometry.PolyLineTo(new[]
            {
                panel.TopRight, new Point(panel.Right, panel.Bottom - Cut), new Point(panel.Right - Cut, panel.Bottom), panel.BottomLeft, new Point(panel.X, panel.Y + Cut)
            }, isStroked: true, isSmoothJoin: false);
        }
        drawing.DrawGeometry(Panel, PanelPen, outline);
        DrawReactor(drawing, time, new Point(panel.X + 48, panel.Y + height / 2), 26);

        Double left = panel.X + 96, room = panel.Right - left - 18;
        TimeSpan taken = _clock.Elapsed;
        FormattedText seconds = Format(taken.TotalMinutes >= 1 ? $"{(Int32)taken.TotalMinutes} min {taken.Seconds:00} s" : $"{(Int32)taken.TotalSeconds} s", 12, Dim);
        FormattedText what = Format(_lines.Count > 0 ? _lines[^1].Text : "Working", 13, Text);
        // A long line goes on under itself, once.
        what.MaxTextWidth = Math.Max(20, room - 84);
        what.MaxLineCount = 2;
        what.Trimming = TextTrimming.CharacterEllipsis;
        drawing.DrawText(what, new Point(left, panel.Y + 38 - what.Height / 2));
        drawing.DrawText(seconds, new Point(panel.Right - 18 - seconds.Width, panel.Y + 30));
        DrawBar(drawing, time, new Rect(left, panel.Y + 70, room, 5));
    }

    #endregion

    #region Helpers

    /// <summary>As much of a line as was typed by now, with the cursor.</summary>
    private String Typed((String Text, TimeSpan At) line, Double time)
    {
        if (!_moves)
        {
            return line.Text;
        }
        Int32 shown = (Int32)Math.Min(line.Text.Length, (_clock.Elapsed - line.At).TotalSeconds * 70);
        return line.Text[..shown] + (time % 0.8 < 0.5 ? "_" : "");
    }

    /// <summary>Cuts a line that is wider than its place. Each sign of the fixed-width font is 0.6 of its size wide.</summary>
    private static String Fitting(String line, Double width, Double size)
    {
        Int32 room = Math.Max(4, (Int32)(width / (size * 0.6)));
        return line.Length <= room ? line : line[..(room - 3)] + "...";
    }

    /// <summary>Text ready to draw; kept, because making it is the slow part.</summary>
    private FormattedText Format(String text, Double size, Brush brush, Boolean isDisplay = false)
    {
        if (!_texts.TryGetValue((text, size, brush, isDisplay), out FormattedText? made))
        {
            made = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, isDisplay ? Display : Mono, size, brush, _pixels) { MaxLineCount = 1 };
            _texts[(text, size, brush, isDisplay)] = made;
        }
        return made;
    }

    /// <summary>A point on a circle; 0 degrees is at the right, and it goes clockwise.</summary>
    private static Point On(Point center, Double radius, Double degrees)
    {
        Double angle = degrees * Math.PI / 180;
        return new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
    }

    /// <summary>A number from 0 up to 1 that is always the same for the same two.</summary>
    private static Double Hash(Int32 first, Int32 second)
    {
        UInt32 mixed = unchecked((UInt32)(first * 374761393 + second * 668265263));
        mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177);
        return ((mixed ^ (mixed >> 16)) & 0xFFFFFF) / (Double)0x1000000;
    }

    #endregion
}
