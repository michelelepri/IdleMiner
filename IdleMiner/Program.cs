namespace Service
{
   #region using

   using System;
   using System.Diagnostics;
   using System.Threading;
   using System.Windows.Forms;
   using Common.Logging;
   using Service.Properties;

   #endregion
   static class Program
   {
      private static readonly ILog _log = LogManager.GetCurrentClassLogger();

      public static bool IgnorePoclbmChecks = false;
      //public static bool StartToTray = true;

      /// <summary>
      /// The main entry point for the application.
      /// </summary>
      [STAThread]
      static void Main(string[] args)
      {
         // Set the unhandled exception mode to force all Windows Forms errors to go through
         // our handler.
         Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

         // Add the event handler for handling non-UI thread exceptions to the event. 
         AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(OnNotManagedException);

         Application.ThreadException += ApplicationOnThreadException;

         //foreach (var a in args)
         //{
         //   switch (a)
         //   {
         //      //case @"/no-poclbm":
         //      //    IgnorePoclbmChecks = true;
         //      //    break;
         //      case @"/notray":
         //         StartToTray = false;
         //         break;
         //   }
         //}
         //// Preflight checks
         //if (!File.Exists("poclbm.exe") && !IgnorePoclbmChecks)
         //{
         //    MessageBox.Show(
         //        Resources.Unable_To_Find_poclbm_Message,
         //        Resources.Unable_To_Find_poclbm_Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
         //    Application.Exit();
         //}
         //else
         //{
         Application.EnableVisualStyles();
         Application.SetCompatibleTextRenderingDefault(false);

         if (Settings.Default.SingleInstance)
         {
            try
            {
               using (new SingleGlobalInstance(1000)) //1000ms timeout on global lock
               {
                  Start();
                  Environment.Exit(0);
               }
            }
            catch (TimeoutException)
            {
               _log.Info(f => f("Already started"));
               Environment.Exit(1);
            }
            catch (Exception ex)
            {
               _log.Debug(f => f("Error"), ex);
               Environment.Exit(2);
            }
         }
         else
         {
            Start();
         }
      }

      private static void Start()
      {
         var form = new MainForm { ForseInvisibility = true };
         form.Start();
         Application.Run(form);
         Environment.Exit(0);
      }

      private static void ApplicationOnThreadException(object sender, ThreadExceptionEventArgs e)
      {
         HandleException(e.Exception);
      }

      static void OnNotManagedException(object sender, UnhandledExceptionEventArgs e)
      {
         var err = e.ExceptionObject as Exception;

         HandleException(err);
      }

      private static void HandleException(Exception ex)
      {
         if (ex != null)
         {
            _log.Error("Errore", ex);
         }

         Application.Exit();

         try
         {
            Process.GetCurrentProcess().Kill();
         }
         catch (Exception exkil)
         {
            _log.Warn(f => f("Error on kill my self"), exkil);
         }

      }

   }
}
