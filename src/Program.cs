using System;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace CampusNet
{
	internal static class Program
	{
		[STAThread]
		private static void Main(string[] args)
		{
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			if (args.Length > 0 && args[0] == "--self-test")
			{
				SelfTest.Run((args.Length > 1) ? args[1] : Application.StartupPath);
				return;
			}
			bool createdNew;
			string instanceName = "CampusNetLoginHelper-" + WindowsIdentity.GetCurrent().User.Value;
			bool automatic = Array.IndexOf(args, "--auto") >= 0;
			using (Mutex mutex = new Mutex(true, "Local\\" + instanceName, out createdNew))
			{
				if (!createdNew)
				{
					if (!automatic && !SingleInstanceWindow.RequestShow(instanceName))
					{
						MessageBox.Show("未能唤出已运行的窗口。若托盘中仍是旧版本，请先退出旧版，再打开新版。", "校园网自动登录");
					}
					return;
				}
				try
				{
					using (var activation = new SingleInstanceWindow(instanceName))
					using (var form = new MainForm(automatic))
					{
						activation.OnShow = form.RestoreFromShortcut;
						Application.Run(form);
					}
				}
				finally
				{
					mutex.ReleaseMutex();
				}
			}
		}
	}
}
