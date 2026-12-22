using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace WinterDesktop
{
	internal static class Program
	{
		[STAThread]
		private static void Main(string[] args)
		{
			if (args.Length == 3 && args[0] == "--finish-update") {
				UpdateInstaller.Finish(args[1],args[2]);
				return;
			}
			Log.Init();
			Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
			{
				Log.Error("необработанное исключение UI-потока", e.Exception);
			};
			AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
			{
				Log.Error("фатальное необработанное исключение", e.ExceptionObject as Exception);
			};
			UpdateInstaller.CleanOldDownloads();
			bool createdNew;
			using (new Mutex(initiallyOwned: true, "Local\\WinterDesktop.SoftSnow.v2", out createdNew))
			{
				if (!createdNew)
				{
					return;
				}
				Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
				try
				{
					try
					{
						Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
					}
					catch (EntryPointNotFoundException)
					{
						Native.SetProcessDPIAware();
					}
					Application.EnableVisualStyles();
					Application.SetCompatibleTextRenderingDefault(defaultValue: false);
					var desktop=new SnowWindow();
                    if(Array.IndexOf(args,"--background")<0)
                        desktop.Shown += delegate { desktop.BeginInvoke((Action)desktop.OpenOptions); };
                    Log.Info("приложение запущено");
                    Application.Run(desktop);
                    Log.MarkCleanExit();
					Log.Info("приложение завершено штатно");
				}
				catch (Exception ex2)
				{
					Log.Error("сбой приложения", ex2);
					try
					{
						string directoryName = Path.GetDirectoryName(Preferences.FilePath);
						Directory.CreateDirectory(directoryName);
						File.WriteAllText(Path.Combine(directoryName, "error.log"), string.Concat(DateTime.Now, Environment.NewLine, ex2));
					}
					catch (IOException)
					{
					}
					catch (UnauthorizedAccessException)
					{
					}
					MessageBox.Show("Не удалось продолжить работу. Перезапустите приложение.\nЕсли журнал удалось сохранить, он находится в %LOCALAPPDATA%\\QuietSnow\\error.log.", "snowlit", MessageBoxButtons.OK, MessageBoxIcon.Hand);
				}
			}
		}
	}
}

