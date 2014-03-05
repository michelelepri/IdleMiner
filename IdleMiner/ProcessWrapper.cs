namespace Service
{
   #region using

   using System;
   using System.Collections.Generic;
   using System.Diagnostics;
   using System.Linq;
   using System.Text;
   using System.Threading;
   using Common.Logging;
   using Service.Services;

   #endregion
   public class ProcessWrapper : DisposableBaseClass
   {
      private static int _processIndex = 0;
      private readonly ILog _logProcesso = LogManager.GetLogger("Process_" + GetNewProcessIndex());
      private static readonly ILog _log = LogManager.GetCurrentClassLogger();
      private PerformanceCounter _ProcessorTimePerc;

      private bool _isSuspended;
      private Process _Process;

      public ProcessWrapper()
      {
      }
      public ProcessStartInfo ProcessStartInfo { get; set; }

      public CommandConfig.CommandsRow Command { get; set; }

      public Process Process
      {
         get { return _Process; }
         private set { _Process = value; }
      }
      public Job Job { get; private set; }

      /// <summary>
      /// Increment atomic of _processIndex
      /// </summary>
      /// <returns></returns>
      private static int GetNewProcessIndex()
      {
         Interlocked.Increment(ref _processIndex);
         return _processIndex;
      }

      public void SetProcess(Process value, bool procesorrTimeControl)
      {
         _Process = value;
         if (value != null && procesorrTimeControl)
         {
            // Build the instance name from the pid to get #nb based instance name
            string instanceName = GetProcessInstanceName(value.Id);
            this._ProcessorTimePerc = new PerformanceCounter("Process", "% Processor Time", instanceName, true);

            // Init the perf counter 
            this._ProcessorTimePerc.NextValue();
            this._isSuspended = false;
         }
      }

      public bool IsRunning()
      {
         if (Process == null)
         {
            return false;
         }
         return !Process.HasExited;
      }

      /// <summary>
      /// Chiude il processo
      /// </summary>
      public void CloseProcess()
      {
         _log.Info("CloseProcess");

         if (Process != null)
         {
            try
            {
               _log.Info(f => f("Closing: id={2} {0} {1}", Process.StartInfo.FileName, Process.StartInfo.Arguments, Process.Id));
            }
            // ReSharper disable EmptyGeneralCatchClause
            catch (Exception)
            // ReSharper restore EmptyGeneralCatchClause
            { }
            try
            {
               Process.CancelOutputRead();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in CancelOutputRead"), ex);
            }
            try
            {
               Process.CancelErrorRead();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in CancelErrorRead"), ex);
            }

            if (Process.HasExited)
            {
               try
               {
                  Process.CloseMainWindow();
               }
               catch (Exception ex)
               {
                  _log.Warn(f => f("Error in Close"), ex);
               }
               try
               {
                  Process.Close();
               }
               catch (Exception ex)
               {
                  _log.Warn(f => f("Error in Close"), ex);
               }
            }

            try
            {
               Process.Kill();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in Kill"), ex);
            }
            try
            {
               Process.CloseMainWindow();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in Close"), ex);
            }
            try
            {
               Process.Close();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in Close"), ex);
            }
            Process = null;
         }
         if (Job != null)
         {
            try
            {
               Job.Close();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error on Job.Close()"), ex);
            }
            Job = null;
         }
      }

      protected override void Dispose(bool disposing)
      {
         base.Dispose(disposing);

         CloseProcess();
      }

      public PerformanceCounter ProcessorTimePerc
      {
         get { return this._ProcessorTimePerc; }
      }

      public bool isSuspended
      {
         get { return this._isSuspended; }


         set { this._isSuspended = value; }
      }

      private static string GetProcessInstanceName(int pid)
      {
         var cat = new PerformanceCounterCategory("Process");

         string[] instances = cat.GetInstanceNames();

         foreach (string instance in instances)
         {
            using (var cnt = new PerformanceCounter("Process",
               "ID Process", instance, true))
            {
               if ((int)cnt.RawValue == pid)
               {
                  return instance;
               }
            }
         }

         throw new Exception("Could not find performance counter " +
                             "instance name for current process. This is truly strange ...");
      }

      public bool Start(bool limitCpuUsage)
      {
         if (Process != null)
         {
            _log.Warn(f => f("Unable to start process (Process != null)"));
            return false;
         }
         try
         {
            _log.Info(f => f("Start: {0} {1}", Command.FilePath, Command.Arguments));
            Process = Process.Start(ProcessStartInfo);
            if (Process == null)
            {
               _log.Warn(f => f("Start null! {0} {1}", Command.FilePath, Command.Arguments));
               return false;
            }
            if(this.Command.MonitorOutput)
            {
               Process.ErrorDataReceived += ProcessOnErrorDataReceived;
               Process.OutputDataReceived += ProcessOnOutputDataReceived;
               Process.BeginErrorReadLine();
               Process.BeginOutputReadLine();
            }
            Process.Exited += StartOnExited;
            try
            {
               Process.PriorityClass = Command.ProcessPriority;
               SetProcess(Process, limitCpuUsage);
               Job = new Job();
               Job.AddProcess(Process.Handle);
               _log.Info(f => f("Started: id={2} {0} {1}", Command.FilePath, Command.Arguments, Process.Id));

               return true;
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Something gone wrong with the process pivoke.."), ex);
               try
               {
                  Process.Close();
               }
               // ReSharper disable EmptyGeneralCatchClause
               catch (Exception) { }
               try
               {
                  Process.Kill();
               }
               catch (Exception) { }
               try
               {
                  Process.Dispose();
               }
               catch (Exception) { }
               // ReSharper restore EmptyGeneralCatchClause
               Process = null;
            }
         }
         catch (Exception ex)
         {
            _log.Error(f => f("Errore all'avvio di: {0} {1}", Command.FilePath, Command.Arguments), ex);
         }
         return false;
         //_miningProcess.OutputDataReceived += MiningProcessOnOutputDataReceived;
         //_miningProcess.BeginOutputReadLine();
      }

      private void StartOnExited(object sender, EventArgs eventArgs)
      {
         _logProcesso.Info(f => f("OnExited"));
      }

      private void ProcessOnOutputDataReceived(object sender, DataReceivedEventArgs e)
      {
         if (!string.IsNullOrEmpty(e.Data))
         {
            _logProcesso.Warn(f => f("{0}", e.Data));
         }
      }

      private void ProcessOnErrorDataReceived(object sender, DataReceivedEventArgs e)
      {
         if (!string.IsNullOrEmpty(e.Data))
         {
            _logProcesso.Warn(f => f("{0}", e.Data));
         }
      }
   }
}
