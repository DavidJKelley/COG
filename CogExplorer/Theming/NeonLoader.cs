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

using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CogExplorer.Theming;

/// <summary>
/// The loading screen of the desktop apps. It lies over a window's content, in the same Grid. While the app starts it hides the content,
/// which would otherwise show every view on top of each other until its data is there; RevealAsync lays the content out behind it and fades away.
/// Later, Work lays it thinly over the content while something runs: clicks and keys for the content wait, but the window can be moved, resized,
/// minimized and closed. The picture is drawn by NeonScene on a thread of its own, so it goes on moving whatever the window is doing.
/// </summary>
public sealed class NeonLoader : FrameworkElement
{
    #region Fields and construction

    /// <summary>Work that is done sooner than this shows nothing, so that quick answers do not flash.</summary>
    private static readonly TimeSpan ShowsAfter = TimeSpan.FromMilliseconds(300);
    private readonly DispatcherTimer _delay = new() { Interval = ShowsAfter };
    private HostVisual? _host;
    private NeonScene? _scene;
    private Window? _window;
    private FrameworkElement? _covers;
    private Boolean _isStarting, _isModal, _fades;
    private Int32 _works;
    private String _said = "", _hint = "";

    /// <summary>Creates the loader; it shows nothing until it covers a starting window or work begins.</summary>
    public NeonLoader()
    {
        Visibility = Visibility.Collapsed;
        _delay.Tick += (_, _) => { _delay.Stop(); Update(); };
        Loaded += (_, _) => Attach();
    }

    #endregion

    #region Properties

    /// <summary>The name shown large while the app starts.</summary>
    public String Title { get; set; } = "Loading";

    /// <summary>The content to hide until RevealAsync. Leave it out for a window that is ready at once.</summary>
    public FrameworkElement? Covers
    {
        get => _covers;
        set
        {
            _covers = value;
            _isStarting = value != null;
            if (value != null)
            {
                value.Visibility = Visibility.Collapsed;
                Visibility = Visibility.Visible;
            }
        }
    }

    /// <summary>True while the content must not get clicks and keys.</summary>
    public Boolean IsBlocking => _isStarting || _works > 0;

    /// <summary>True once the window is closed. Work that ends after that has nothing left to show, and a dialog would have no owner.</summary>
    public Boolean IsClosed { get; private set; }

    /// <summary>What Esc and a click do while the app starts, for a start that can be cut short; null for nothing.</summary>
    public Action? Skip { get; private set; }

    #endregion

    #region Starting

    /// <summary>Shows what is being done.</summary>
    public void Say(String text)
    {
        _scene?.Say(text);
        _said = text;
    }

    /// <summary>Shows how the start can be cut short.</summary>
    public void Offer(String hint, Action skip)
    {
        Skip = skip;
        _hint = hint;
        _scene?.Offer(hint);
    }

    /// <summary>Lays out the content behind the loading screen, and fades it away once that is done.</summary>
    public async Task RevealAsync()
    {
        if (!_isStarting || _covers == null)
        {
            return;
        }
        Skip = null;
        _hint = "";
        _covers.Visibility = Visibility.Visible;
        // Below Render and Loaded: the content is laid out and drawn once by then.
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
        _isStarting = false;
        if (_works > 0)
        {
            Update();
            return;
        }
        if (!SystemParameters.ClientAreaAnimation)
        {
            Update();
            return;
        }
        _fades = true;
        IsHitTestVisible = false;
        DoubleAnimation fade = new(1, 0, TimeSpan.FromMilliseconds(420)) { FillBehavior = FillBehavior.Stop };
        fade.Completed += (_, _) =>
        {
            _fades = false;
            IsHitTestVisible = true;
            Update();
        };
        BeginAnimation(OpacityProperty, fade);
    }

    #endregion

    #region Work

    /// <summary>Covers the content while something runs, until what it returns is disposed. Work inside other work counts as one.</summary>
    public IDisposable Work(String what)
    {
        Say(what);
        if (_works++ == 0)
        {
            Attach();
            ComponentDispatcher.EnterThreadModal += ModalBegins;
            ComponentDispatcher.LeaveThreadModal += ModalEnds;
            if (_window != null)
            {
                _window.Cursor = Cursors.AppStarting;
            }
            _delay.Start();
            Update();
        }
        return new Ending(this);
    }

    /// <summary>Ends one piece of work.</summary>
    private void End()
    {
        if (--_works > 0)
        {
            return;
        }
        ComponentDispatcher.EnterThreadModal -= ModalBegins;
        ComponentDispatcher.LeaveThreadModal -= ModalEnds;
        _isModal = false;
        _delay.Stop();
        if (_window != null)
        {
            _window.Cursor = null;
        }
        Update();
    }

    /// <summary>A dialog asks something: nothing moves behind it.</summary>
    private void ModalBegins(Object? sender, EventArgs e)
    {
        _isModal = true;
        Update();
    }

    /// <summary>The dialog closed, and the work goes on.</summary>
    private void ModalEnds(Object? sender, EventArgs e)
    {
        _isModal = false;
        Update();
    }

    /// <summary>Ends the work once.</summary>
    private sealed class Ending(NeonLoader loader) : IDisposable
    {
        private NeonLoader? _loader = loader;

        /// <summary>Ends the work.</summary>
        public void Dispose() => Interlocked.Exchange(ref _loader, null)?.End();
    }

    #endregion

    #region Showing

    /// <summary>Follows the window's keys and closing, once.</summary>
    private void Attach()
    {
        if (_window == null && Window.GetWindow(this) is Window window)
        {
            _window = window;
            window.PreviewKeyDown += Window_PreviewKeyDown;
            window.Closed += (_, _) =>
            {
                IsClosed = true;
                _delay.Stop();
                StopScene();
            };
        }
        Update();
    }

    /// <summary>Keeps keys from the content while it is covered. Alt+F4 and Alt+Space are the window's own.</summary>
    private void Window_PreviewKeyDown(Object sender, KeyEventArgs e)
    {
        if (!IsBlocking || (e.Key == Key.System && e.SystemKey is Key.F4 or Key.Space))
        {
            return;
        }
        e.Handled = true;
        if (_isStarting && e.Key == Key.Escape)
        {
            Skip?.Invoke();
        }
    }

    /// <summary>Shows or hides the loader and its picture.</summary>
    private void Update()
    {
        if (_fades)
        {
            return;
        }
        Visibility = IsBlocking ? Visibility.Visible : Visibility.Collapsed;
        Boolean draws = _isStarting || (_works > 0 && !_delay.IsEnabled && !_isModal);
        if (draws && IsLoaded)
        {
            StartScene();
        }
        else if (!draws)
        {
            StopScene();
        }
    }

    /// <summary>Starts the picture.</summary>
    private void StartScene()
    {
        if (_scene != null)
        {
            _scene.Show(_isStarting, RenderSize);
            return;
        }
        _host = new HostVisual();
        AddVisualChild(_host);
        _scene = new NeonScene(_host, Title, VisualTreeHelper.GetDpi(this).PixelsPerDip, SystemParameters.ClientAreaAnimation, RenderCapability.Tier >> 16 == 0);
        _scene.Show(_isStarting, RenderSize);
        _scene.Say(_said);
        _scene.Offer(_hint);
    }

    /// <summary>Stops the picture and its timer.</summary>
    private void StopScene()
    {
        _scene?.Dispose();
        _scene = null;
        if (_host != null)
        {
            RemoveVisualChild(_host);
            _host = null;
        }
    }

    /// <summary>The picture, when there is one.</summary>
    protected override Int32 VisualChildrenCount => _host == null ? 0 : 1;

    /// <summary>The picture.</summary>
    protected override Visual GetVisualChild(Int32 index) => _host ?? throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>Tells the picture its new size.</summary>
    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        _scene?.Show(_isStarting, info.NewSize);
        InvalidateVisual();
    }

    /// <summary>A click cuts the start short, when that was offered.</summary>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_isStarting)
        {
            Skip?.Invoke();
        }
    }

    /// <summary>Draws nothing that can be seen, but catches the mouse; the picture itself is not the mouse's.</summary>
    protected override void OnRender(DrawingContext drawing) => drawing.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));

    #endregion
}
