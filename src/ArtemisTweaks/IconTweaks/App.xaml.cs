using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using IconTweaks.Core;
using IconTweaks.Views;

namespace IconTweaks;

public partial class App : Application
{
	protected override async void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		DispatcherUnhandledException += OnUnhandled;
		Themes.Apply(Themes.ById(SettingsStore.Default.Current.Theme));
		TaskScheduler.UnobservedTaskException += (object? _, UnobservedTaskExceptionEventArgs args) =>
		{
			args.SetObserved();
		};
		string exe = Environment.ProcessPath;
		if (exe != null)
		{
			Task.Run(async () =>
			{
				for (int n = 0; n < 10; n++)
				{
					if (!File.Exists(exe + ".old"))
					{
						break;
					}
					await Task.Delay(1500);
					Updater.CleanupOld(exe);
				}
			});
		}
		MainWindow mainWindow = await Intro.OpenAsync(() =>
		{
			MainWindow created = new MainWindow();
			MainWindow = created;
			return created;
		});
		if (Enumerable.Contains(e.Args, "--updated"))
		{
			mainWindow.ShowToast($"Updated to Artemis Tweaks {AppVersion.Current}. Your tweaks and settings were kept.", ToastKind.Success);
		}
		await Task.CompletedTask;
	}

	private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		Ui.Toast("Something went wrong: " + e.Exception.Message, ToastKind.Error);
		e.Handled = true;
	}
}
