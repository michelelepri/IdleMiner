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
      }
      public Job Job { get; private set; }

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

         return ! Process.HasExited;
      }

      /// <summary>
      /// Chiude il processo
      /// </summary>
      private void ClearProcess()
      {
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
         }

         if (Process != null)
         {
            try
            {
               _log.Debug(f => f("Chiudo: {0} {1}", Process.StartInfo.FileName, Process.StartInfo.Arguments));
            }
            // ReSharper disable EmptyGeneralCatchClause
            catch (Exception)
            // ReSharper restore EmptyGeneralCatchClause
            {

            }
            if (Process.HasExited)
            {
               try
               {
                  Process.Close();
               }
               catch (Exception ex)
               {
                  _log.Warn(f => f("Error in Close"), ex);
               }
               try
               {
                  Process.Kill();
               }
               catch (Exception ex)
               {
                  _log.Warn(f => f("Error in Kill"), ex);
               }
            }
            // We need to kill the mining process
            try
            {
               Process.CancelOutputRead();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in CancelOutputRead"), ex);
            }
            Thread.Sleep(100);
            try
            {
               Process.Kill();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in Kill"), ex);
            }
            Thread.Sleep(1000);
            try
            {
               Process.Close();
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Error in Close"), ex);
            }
         }
      }

      protected override void Dispose(bool disposing)
      {
         base.Dispose(disposing);

         ClearProcess();

         if (_Process != null)
         {
            _Process.Dispose();
            _Process = null;
         }
         if (Job != null)
         {
            try
            {
               Job.Dispose();
            }
            // ReSharper disable EmptyGeneralCatchClause
            catch (Exception)
            // ReSharper restore EmptyGeneralCatchClause
            {
            }

            Job = null;
         }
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
         try
         {
            _log.Debug(f => f("Avvio: {0} {1}", Command.FilePath, Command.Arguments));
            Process start = Process.Start(ProcessStartInfo);
            if (start == null)
            {
               _log.Warn(f => f("Start nullo! {0} {1}", Command.FilePath, Command.Arguments));
               return false;
            }
            try
            {
               start.PriorityClass = Command.ProcessPriority;
               SetProcess(start, limitCpuUsage);
               Job = new Job();
               Job.AddProcess(start.Handle);
               return true;
            }
            catch (Exception ex)
            {
               _log.Warn(f => f("Something gone wrong with the process pivoke.."), ex);
               try
               {
                  start.Close();
               }
               // ReSharper disable EmptyGeneralCatchClause
               catch (Exception) { }
               try
               {
                  start.Kill();
               }
               catch (Exception) { }
               try
               {
                  start.Dispose();
               }
               catch (Exception) { }
               // ReSharper restore EmptyGeneralCatchClause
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
   }
}
