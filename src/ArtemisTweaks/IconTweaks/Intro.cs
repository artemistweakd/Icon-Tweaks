using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IconTweaks.Core;

namespace IconTweaks;

/// <summary>
/// The start-up animation: the logo draws itself straight onto the desktop (no background), spins twice, its stars glint,
/// and the app fades in underneath while the logo fades out.
/// It runs on its own thread, so it stays smooth while the main window loads. The main window is loaded hidden
/// (cloaked by Windows), and every path ends with it visible: a problem here can only skip the animation.
/// </summary>
internal sealed class Intro
{
	private const double LogoSize = 280.0;

	/// <summary>How long the logo is on screen before the app may start fading in.</summary>
	private static readonly TimeSpan LogoTime = TimeSpan.FromMilliseconds(2600);

	/// <summary>The spin: when it starts, how long it takes, and how many full turns.</summary>
	private const int SpinAt = 650;

	private const int SpinTime = 1450;

	private const int Turns = 2;

	private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(700);

	private static readonly TimeSpan GiveUp = TimeSpan.FromSeconds(4);

	private static readonly TaskCompletionSource Done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

	/// <summary>Completes when the app is on screen, with or without the animation. Pop-ups wait for this.</summary>
	public static Task Finished => Done.Task;

	private readonly TaskCompletionSource<bool> _shown = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

	private readonly BitmapSource _logo;

	private readonly Stopwatch _clock = new Stopwatch();

	private Window _window;

	private Image _app;

	private Grid _mark;

	private ScaleTransform _markScale;

	private nint _handle;

	private Dispatcher _dispatcher;

	private Intro(BitmapSource logo)
	{
		_logo = logo;
	}

	/// <summary>Starts the logo, or returns null when Windows' "Animation effects" setting is off.</summary>
	private static Intro TryStart()
	{
		if (AppConfig.Current.NoIntro || !SystemParameters.ClientAreaAnimation || RenderCapability.Tier >> 16 == 0)
		{
			return null;
		}
		try
		{
			BitmapImage logo = new BitmapImage();
			logo.BeginInit();
			logo.CacheOption = BitmapCacheOption.OnLoad;
			logo.UriSource = new Uri("pack://application:,,,/Assets/IconTweaks-256.png");
			logo.EndInit();
			logo.Freeze();
			Intro intro = new Intro(logo);
			Thread thread = new Thread(intro.Run)
			{
				IsBackground = true,
				Name = "Intro"
			};
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
			return intro;
		}
		catch (Exception)
		{
			return null;
		}
	}

	/// <summary>Plays the logo while <paramref name="create"/> builds the main window, then fades into it.</summary>
	public static async Task<T> OpenAsync<T>(Func<T> create) where T : Window
	{
		Intro intro = TryStart();
		T window;
		try
		{
			window = create();
		}
		catch
		{
			intro?.Close();
			throw;
		}
		bool cloaked = false;
		try
		{
			if (intro != null)
			{
				window.SourceInitialized += delegate
				{
					cloaked = Cloak(window, true);
				};
			}
			window.Show();
			if (cloaked)
			{
				await intro.RevealAsync(window);
			}
		}
		catch (Exception) when (intro != null && window.IsLoaded)
		{
			// Skip the rest of the animation and just show the app.
		}
		finally
		{
			if (cloaked)
			{
				Cloak(window, false);
				window.Activate();
				// Keep the last frame up until the real window has painted, so there's no flash.
				await Task.Delay(200);
			}
			intro?.Close();
			Done.TrySetResult();
		}
		return window;
	}

	private async Task RevealAsync(Window window)
	{
		if (await Task.WhenAny(_shown.Task, Task.Delay(GiveUp)) != _shown.Task || !await _shown.Task)
		{
			return;
		}
		// Let the home page finish its layout, and the logo finish its entrance.
		await window.Dispatcher.InvokeAsync(delegate
		{
		}, DispatcherPriority.ContextIdle);
		TimeSpan left = LogoTime - _clock.Elapsed;
		if (left > TimeSpan.Zero)
		{
			await Task.Delay(left);
		}
		// Both windows open in the middle of the screen. Line them up exactly in case the mouse changed monitors.
		nint main = new WindowInteropHelper(window).Handle;
		if (GetWindowRect(_handle, out Rect32 a) && GetWindowRect(main, out Rect32 b) && (a.Left != b.Left || a.Top != b.Top))
		{
			SetWindowPos(main, 0, a.Left, a.Top, 0, 0, 0x0001 | 0x0004 | 0x0010);
			await window.Dispatcher.InvokeAsync(delegate
			{
			}, DispatcherPriority.ContextIdle);
		}
		FrameworkElement root = (FrameworkElement)window.Content;
		DpiScale dpi = VisualTreeHelper.GetDpi(window);
		RenderTargetBitmap picture = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(root.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
		picture.Render(root);
		picture.Freeze();
		Size size = new Size(root.ActualWidth, root.ActualHeight);
		TaskCompletionSource faded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		_ = _dispatcher.BeginInvoke(() => FadeInto(picture, size, faded));
		await Task.WhenAny(faded.Task, Task.Delay(GiveUp));
	}

	private void Close()
	{
		_shown.Task.ContinueWith(delegate
		{
			_dispatcher?.BeginInvokeShutdown(DispatcherPriority.Send);
		});
	}

	// ---------- everything below runs on the intro's own thread

	private void Run()
	{
		try
		{
			_dispatcher = Dispatcher.CurrentDispatcher;
			_dispatcher.UnhandledException += (object _, DispatcherUnhandledExceptionEventArgs e) =>
			{
				e.Handled = true;
				_dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
			};
			Build();
			_window.Show();
			_clock.Start();
			_shown.TrySetResult(true);
			Dispatcher.Run();
		}
		catch (Exception)
		{
			_shown.TrySetResult(false);
		}
	}

	private void Build()
	{
		// The same size as the main window opens at, so the fade lines up.
		Rect area = SystemParameters.WorkArea;
		_app = new Image
		{
			Stretch = Stretch.Fill,
			Opacity = 0.0,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};
		_markScale = new ScaleTransform(0.92, 0.92);
		ScaleTransform spin = new ScaleTransform(1.0, 1.0);
		_mark = new Grid
		{
			Width = LogoSize,
			Height = LogoSize,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			RenderTransformOrigin = new Point(0.5, 0.5),
			RenderTransform = new TransformGroup
			{
				Children = { _markScale, spin }
			}
		};
		Image logo = new Image
		{
			Source = _logo,
			Effect = new DropShadowEffect
			{
				Color = Colors.Black,
				BlurRadius = 26.0,
				ShadowDepth = 0.0,
				Opacity = 0.7
			}
		};
		RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);

		// The logo is drawn from the bottom left to the top right.
		GradientStop solid = new GradientStop(Colors.Black, -0.3);
		GradientStop clear = new GradientStop(Colors.Transparent, 0.0);
		logo.OpacityMask = new LinearGradientBrush(new GradientStopCollection { solid, clear }, new Point(0.0, 1.0), new Point(1.0, 0.0));
		_mark.Children.Add(logo);

		// A band of light that crosses the metal, cut to the logo's shape.
		TranslateTransform sweep = new TranslateTransform(-1.0, 0.0);
		_mark.Children.Add(new Rectangle
		{
			Fill = new LinearGradientBrush(new GradientStopCollection
			{
				new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.36),
				new GradientStop(Color.FromArgb(215, 255, 255, 255), 0.5),
				new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.64)
			}, new Point(0.0, 0.35), new Point(1.0, 0.65))
			{
				RelativeTransform = sweep
			},
			OpacityMask = new ImageBrush(_logo)
		});

		// The two stars that are already part of the logo.
		Canvas stars = new Canvas();
		AddStar(stars, 0.738, 0.385, 62.0, SpinAt + SpinTime - 80);
		AddStar(stars, 0.211, 0.617, 50.0, SpinAt + SpinTime + 60);
		_mark.Children.Add(stars);

		_window = new Window
		{
			Title = "Artemis Tweaks",
			WindowStyle = WindowStyle.None,
			AllowsTransparency = true,
			Background = Brushes.Transparent,
			ResizeMode = ResizeMode.NoResize,
			ShowInTaskbar = false,
			ShowActivated = false,
			Topmost = true,
			UseLayoutRounding = true,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			Width = Math.Min(1180.0, Math.Max(980.0, area.Width - 40.0)),
			Height = Math.Min(820.0, Math.Max(620.0, area.Height - 40.0)),
			Content = new Grid
			{
				Children = { _app, _mark }
			}
		};
		_window.SourceInitialized += delegate
		{
			_handle = new WindowInteropHelper(_window).Handle;
			// Clicks go through to whatever is underneath, and it stays out of Alt+Tab.
			SetWindowLong(_handle, -20, GetWindowLong(_handle, -20) | 0x20 | 0x80 | 0x08000000);
		};
		_window.Loaded += delegate
		{
			CubicEase ease = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			solid.BeginAnimation(GradientStop.OffsetProperty, Move(-0.3, 1.0, 0, 700, null));
			clear.BeginAnimation(GradientStop.OffsetProperty, Move(0.0, 1.3, 0, 700, null));
			_markScale.BeginAnimation(ScaleTransform.ScaleXProperty, Move(0.92, 1.0, 0, 1300, ease));
			_markScale.BeginAnimation(ScaleTransform.ScaleYProperty, Move(0.92, 1.0, 0, 1300, ease));
			sweep.BeginAnimation(TranslateTransform.XProperty, Move(-1.0, 1.0, SpinAt + SpinTime - 150, 650, null));
			spin.BeginAnimation(ScaleTransform.ScaleXProperty, Spin());
		};
	}

	/// <summary>Turns the logo around its upright middle like a coin: its width follows the cosine of the angle.</summary>
	private static DoubleAnimationUsingKeyFrames Spin()
	{
		const int steps = 120;
		DoubleAnimationUsingKeyFrames spin = new DoubleAnimationUsingKeyFrames
		{
			BeginTime = TimeSpan.FromMilliseconds(SpinAt)
		};
		for (int i = 0; i <= steps; i++)
		{
			double t = (double)i / steps;
			double eased = ((t < 0.5) ? (2.0 * t * t) : (1.0 - 2.0 * (1.0 - t) * (1.0 - t)));
			spin.KeyFrames.Add(new LinearDoubleKeyFrame(Math.Cos(eased * Turns * 2.0 * Math.PI), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t * SpinTime))));
		}
		return spin;
	}

	private void AddStar(Canvas canvas, double x, double y, double size, int at)
	{
		double r = size / 2.0;
		ScaleTransform scale = new ScaleTransform(0.0, 0.0);
		Path star = new Path
		{
			// A thin four-pointed glint, like the ones in the logo.
			Data = Geometry.Parse("M0,-1 Q0.05,-0.05 1,0 Q0.05,0.05 0,1 Q-0.05,0.05 -1,0 Q-0.05,-0.05 0,-1 Z"),
			Width = size,
			Height = size,
			Stretch = Stretch.Fill,
			Fill = Brushes.White,
			RenderTransformOrigin = new Point(0.5, 0.5),
			RenderTransform = scale,
			Effect = new DropShadowEffect
			{
				Color = Colors.White,
				BlurRadius = 14.0,
				ShadowDepth = 0.0,
				Opacity = 0.9
			}
		};
		Canvas.SetLeft(star, x * LogoSize - r);
		Canvas.SetTop(star, y * LogoSize - r);
		canvas.Children.Add(star);
		star.Loaded += delegate
		{
			DoubleAnimationUsingKeyFrames glint = new DoubleAnimationUsingKeyFrames
			{
				BeginTime = TimeSpan.FromMilliseconds(at)
			};
			glint.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
			glint.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220)), new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}));
			glint.KeyFrames.Add(new EasingDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(620)), new CubicEase
			{
				EasingMode = EasingMode.EaseIn
			}));
			scale.BeginAnimation(ScaleTransform.ScaleXProperty, glint);
			scale.BeginAnimation(ScaleTransform.ScaleYProperty, glint);
		};
	}

	private void FadeInto(BitmapSource picture, Size size, TaskCompletionSource faded)
	{
		_app.Source = picture;
		_app.Width = size.Width;
		_app.Height = size.Height;
		if (Environment.OSVersion.Version.Build >= 22000)
		{
			// Windows 11 rounds the real window's corners.
			_app.Clip = new RectangleGeometry(new Rect(size), 8.0, 8.0);
		}
		SineEase ease = new SineEase
		{
			EasingMode = EasingMode.EaseInOut
		};
		int ms = (int)FadeTime.TotalMilliseconds;
		DoubleAnimation show = Move(0.0, 1.0, 0, ms, ease);
		show.Completed += delegate
		{
			faded.TrySetResult();
		};
		_app.BeginAnimation(UIElement.OpacityProperty, show);
		_mark.BeginAnimation(UIElement.OpacityProperty, Move(1.0, 0.0, 100, ms - 150, ease));
		_markScale.BeginAnimation(ScaleTransform.ScaleXProperty, Move(1.0, 1.08, 0, ms, ease));
		_markScale.BeginAnimation(ScaleTransform.ScaleYProperty, Move(1.0, 1.08, 0, ms, ease));
	}

	private static DoubleAnimation Move(double from, double to, int delay, int ms, IEasingFunction ease)
	{
		return new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
		{
			BeginTime = TimeSpan.FromMilliseconds(delay),
			EasingFunction = ease
		};
	}

	// ---------- Windows

	/// <summary>Hides a window without closing it: it still loads and draws, but Windows doesn't put it on screen.</summary>
	private static bool Cloak(Window window, bool on)
	{
		int value = (on ? 1 : 0);
		return Native.DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 13, ref value, 4) == 0;
	}

	private struct Rect32
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint window, out Rect32 rect);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

	[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
	private static extern int GetWindowLong(nint window, int index);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
	private static extern int SetWindowLong(nint window, int index, int value);
}
