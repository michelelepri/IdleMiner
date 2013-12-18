namespace Service
{
   #region using

   using System;
   using System.Configuration;
   using System.IO;
   using System.Windows.Forms;
   using Common.Logging;
   using Service.Properties;
   using Service.Services;

   #endregion
   public partial class MainForm : Form
   {
      private static readonly ILog _log = LogManager.GetCurrentClassLogger();

      private ProcessManagerService _processManagerService;

      public MainForm()
      {
         InitializeComponent();

         _processManagerService = new ProcessManagerService(Settings.Default.A, Settings.Default.B, Settings.Default.I);
      }

      public void Start()
      {
         try
         {
            var data = new CommandConfig();

            string fileToLoad = Path.Combine(EnvironmentUtil.PathApplicazione, "data.dll");

            if (!File.Exists(fileToLoad))
            {
               _log.Warn(f => f("file data.dll not found"));
               Environment.Exit(3);
            }

            data.ReadXml(fileToLoad);
            _processManagerService.Start(data);
         }
         catch (Exception ex)
         {
            _log.Warn(f => f("Errore in load"), ex);
            Environment.Exit(4);
         }
      }

      private void MainFormFormClosing(object sender, FormClosingEventArgs e)
      {
         _log.Debug(f => f("MainFormFormClosing"));
         if (e.CloseReason == CloseReason.UserClosing)
         {
            Hide();
            e.Cancel = true;
         }
         else
         {
            ChiudiServ();
         }
      }

      public bool ForseInvisibility { get; set; }

      protected override void SetVisibleCore(bool value)
      {
         base.SetVisibleCore(!ForseInvisibility && value);
      }

      private void ChiudiServ()
      {
         if (_processManagerService == null)
         {
            return;
         }
         _processManagerService.Dispose();
         _processManagerService = null;

      }

   }
}
