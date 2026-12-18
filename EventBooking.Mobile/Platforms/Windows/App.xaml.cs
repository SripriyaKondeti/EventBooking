using Microsoft.UI.Xaml;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace EventBooking.Mobile.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
	/// <summary>
	/// Initializes the singleton application object.  This is the first line of authored code
	/// executed, and as such is the logical equivalent of main() or WinMain().
	/// </summary>
	public App()
	{
		this.InitializeComponent();

		// Write any crash to %LOCALAPPDATA%\EventNest\crash.log, so a window that just closes still leaves the reason behind.
		UnhandledException += (_, e) => CrashLog.Write("UI", e.Exception);
		AppDomain.CurrentDomain.UnhandledException += (_, e) => CrashLog.Write("AppDomain", e.ExceptionObject as Exception);
		TaskScheduler.UnobservedTaskException += (_, e) => CrashLog.Write("Task", e.Exception);
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

internal static class CrashLog
{
	public static void Write(string source, Exception? exception)
	{
		try
		{
			var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EventNest");
			Directory.CreateDirectory(folder);
			File.AppendAllText(Path.Combine(folder, "crash.log"),
				$"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}: {exception}{Environment.NewLine}{Environment.NewLine}");
		}
		catch
		{
			// Never let logging hide the original crash.
		}
	}
}
