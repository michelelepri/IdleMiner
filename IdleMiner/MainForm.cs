using System.Data;

namespace IdleMiner
{
   #region using

   using System;
   using System.Drawing;
   using System.Globalization;
   using System.IO;
   using System.Collections.Generic;
   using System.ComponentModel;
   using System.Linq;
   using System.Management;
   using System.Security.Cryptography;
   using System.Text;
   using System.Text.RegularExpressions;
   using System.Threading;
   using System.Diagnostics;
   using System.Windows.Forms;
   using Common.Logging;
   using IdleMiner.Properties;
   using IdleMiner.Services;
   using Microsoft.Win32;
   using System.Security;
   using System.Runtime.InteropServices;

   #endregion
   public partial class MainForm : Form
   {
      private static readonly ILog _log = LogManager.GetCurrentClassLogger();

      private ProcessManagerService _processManagerService;

      public MainForm()
      {
         InitializeComponent();

         _processManagerService = new ProcessManagerService();
      }

      protected override void OnLoad(EventArgs e)
      {
         _log.Debug(f => f("OnLoad"));
         base.OnLoad(e);

         try
         {
            var data = new CommandConfig();

            string fileToLoad = Path.Combine(EnvironmentUtil.PathApplicazione, "data.xml");

            if (!File.Exists(fileToLoad))
            {
               _log.Warn(f => f("file data.xml non trovato"));
               this.Close();
               return;
            }

            data.ReadXml(fileToLoad);
            _processManagerService.Start(data);
         }
         catch (Exception ex)
         {
            _log.Warn(f => f("Errore nel load"), ex);
            this.Close();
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

      private void ChiudiServ()
      {
         if (_processManagerService == null)
         {
            return;
         }
         _processManagerService.Dispose();
         _processManagerService = null;

      }

      private void MainFormShown(object sender, EventArgs e)
      {
         if (Program.StartToTray)
            this.Hide();
      }
   }
}
