namespace Service.Services
{
   #region using

   using System;
   using System.Collections.Generic;
   using System.Diagnostics;
   using System.Runtime.InteropServices;
   using System.Threading;
   using System.Windows.Forms;
   using Common.Logging;
   using Service;

   #endregion
   public class ProcessManagerService : DisposableBaseClass
   {
      private readonly bool _onlyRunOnIdle;
      private static readonly ILog _log = LogManager.GetCurrentClassLogger();

      private Thread _thread;

      private bool _closing;
      private CommandConfig _commands;

      private DateTime _lastCheckControl;
      private readonly TimeSpan _checkEver = new TimeSpan(0, 3, 0);

      private List<ProcessWrapper> _miningProcesses;
      private readonly int _maxIdleMS;
      private const int BASE_SLEEP = 100;
      /// <summary>
      ///    The maximum allowed cpu usage that will be shared between processes in the watch list.
      /// </summary>
      private readonly int _maxCpuUsagePercetage = 100 * Environment.ProcessorCount;

      /// <summary>
      /// Sleep corrente (da usare per il controllo della CPU)
      /// </summary>
      private int _sleepTime;

      private static readonly int _useMaxCpuValue = 100 * Environment.ProcessorCount;
      private bool _useCpuLimit;

      public ProcessManagerService(int idleSeconds, int maxCpuUsagePercentage, bool onlyRunOnIdle)
      {
         _onlyRunOnIdle = onlyRunOnIdle;
         _maxIdleMS = idleSeconds * 1000;
         _closing = false;
         _maxCpuUsagePercetage = maxCpuUsagePercentage * Environment.ProcessorCount;

         _sleepTime = BASE_SLEEP;

         _lastCheckControl = DateTime.Now;
      }

      /// <summary>
      /// Indicates if we're running on battery power.
      /// If we are, then disable CPU wasting things like animations, background operations, network, I/O, etc
      /// </summary>
      public static bool IsRunningOnBattery
      {
         get
         {
            PowerLineStatus pls = SystemInformation.PowerStatus.PowerLineStatus;

            //Offline means running on battery
            return (pls == PowerLineStatus.Offline);
         }
      }
      private bool CanCheckProcesses()
      {
         return DateTime.Now - _lastCheckControl > _checkEver;
      }

      private void CheckProcesses()
      {
         foreach (ProcessWrapper proc in this._miningProcesses)
         {
            if (!  proc.IsRunning())
            {
               proc.Start(_useCpuLimit);
            }
         }
      }

      private List<ProcessWrapper> StartAll()
      {
         _log.Info(f => f("StartAll"));
         List<ProcessWrapper> processiToStart = MinerExecutionProcessStartInfo();
         var processiStarted = new List<ProcessWrapper>(processiToStart.Count);
         foreach (ProcessWrapper processWrapp in processiToStart)
         {
            processWrapp.CloseProcess();

            if (processWrapp.Start(_useCpuLimit))
            {
               processiStarted.Add(processWrapp);
            }
         }
         return processiStarted;
      }

      private List<ProcessWrapper> MinerExecutionProcessStartInfo()
      {
         var list = new List<ProcessWrapper>();
         foreach (CommandConfig.CommandsRow command in _commands.Commands)
         {
            list.Add(CreaProcesso(command));
         }

         return list;
      }

      private static ProcessWrapper CreaProcesso(CommandConfig.CommandsRow command)
      {
         var processStartInfo = new ProcessStartInfo(command.FilePath, command.Arguments)
         {
            UseShellExecute = true,
            CreateNoWindow = command.Hide,
            WindowStyle = command.Hide ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Minimized,
            RedirectStandardOutput = command.MonitorOutput,
            RedirectStandardError = command.MonitorOutput,
            ErrorDialog = ! command.Hide,
            WorkingDirectory = command.WorkingPath
         };
         return new ProcessWrapper()
         {
            ProcessStartInfo = processStartInfo, Command = command,
         };
      }

      public void Start(CommandConfig commands)
      {
         if (_commands != null)
         {
            return;
         }

         _log.Info(f => f("Start"));

         _useCpuLimit = UseCpuLimit();
         _commands = commands;

         _thread = new Thread(StartThread);
         _thread.Start();
      }

      public void Close()
      {
         _log.Info(f => f("Close"));

         _closing = true;

         KillAll();

         if (_thread != null)
         {
            try
            {
               if (!_thread.Join(5000))
               {
                  _thread.Abort();
               }
            }
            catch (Exception ex)
            {
               try
               {
                  _log.Warn(f => f("Errore durante l'Abort del thread"), ex);
               }
               // ReSharper disable EmptyGeneralCatchClause
               catch (Exception) { }
               // ReSharper restore EmptyGeneralCatchClause
            }
            _thread = null;
         }
      }

      private void KillAll()
      {
         if (_miningProcesses == null)
         {
            return;
         }
         _log.Info(f => f("KillAll"));

         try
         {
            foreach (ProcessWrapper miningProcess in _miningProcesses)
            {
               miningProcess.Dispose();
            }
         }
         finally
         {
            _miningProcesses = null;
         }
      }

      private bool UseCpuLimit()
      {
         return _maxCpuUsagePercetage < _useMaxCpuValue;
      }

      private void StartThread()
      {
         try
         {
            _log.Info(f => f("StartThread()"));

            while (!IsDisposed && !_closing)
            {
               _log.Debug(f => f("Tick"));
               try
               {
                  var msIdle = GetIdleTimeSpan();
                  if ((msIdle < _maxIdleMS && _onlyRunOnIdle) || IsRunningOnBattery)
                  {
                     _log.Debug(f => f("{0}", msIdle));
                     KillAll();
                     _sleepTime = BASE_SLEEP;
                  }
                  else if ((!_onlyRunOnIdle || msIdle > _maxIdleMS) && _miningProcesses == null)
                  {
                     _miningProcesses = StartAll();
                     _sleepTime = BASE_SLEEP;
                  }
                  else
                  {
                     if (CanCheckProcesses())
                     {
                        CheckProcesses();
                        _lastCheckControl = DateTime.Now;
                     }
                     if (_miningProcesses != null && _useCpuLimit)
                     {
                        //altrimenti faccio la
                        CheckSuspend();
                     }
                  }
               }
               catch (Exception ex)
               {
                  _log.Error(f => f("Errore durante il ciclo del thread"), ex);
               }

               Thread.Sleep(_sleepTime);
            }
         }
         catch (ThreadAbortException abortException)
         {
            if (_closing || IsDisposed)
            {
               _log.Debug(f => f("ThreadAbortException alla chiusura del programma: tutto regolare"),
                  abortException);
               return;
            }
            throw new ApplicationException("ThreadAbortException NON alla chiusura del programma!",
               abortException);
         }
         catch (ThreadInterruptedException threadInterruptedException)
         {
            if (_closing || IsDisposed)
            {
               _log.Debug(f => f("ThreadInterruptedException alla chiusura del programma: tutto regolare"),
                  threadInterruptedException);
               return;
            }
            throw new ApplicationException("ThreadInterruptedException NON alla chiusura del programma!",
               threadInterruptedException);
         }
         catch (Exception ex)
         {
            _log.Error(f => f("Errore nel thread Connessione!"), ex);
         }
         finally
         {
            KillAll();
         }
      }

      public static uint GetIdleTimeSpan()
      {
         var lastInputInfo = new LASTINPUTINFO();
         lastInputInfo.cbSize = (uint)Marshal.SizeOf(lastInputInfo);
         lastInputInfo.dwTime = 0;

         if (GetLastInputInfo(ref lastInputInfo))
         {
            var tickCount = (uint)Environment.TickCount;
            var dwTime = lastInputInfo.dwTime;
            var ris = tickCount - dwTime;

            _log.Debug(f => f("{0} - {1}", tickCount, dwTime));

            return ris;
         }
         return 0;
      }

      private void CheckSuspend()
      {
         _log.Info(f => f("CheckSuspend"));

         // The total cpu usage
         float totalCpuUsage = 0;

         // Get the sum of cpu usage of all processes
         for (int i = this._miningProcesses.Count; i-- > 0; )
         {
            ProcessWrapper processWatcher = this._miningProcesses[i];
            //// Check if the process has exited
            //if (processWatcher.Process.HasExited)
            //{
            //   // Remove this process watcher from the watch list
            //   this._miningProcesses.RemoveAt(i);
            //}
            //else
            //{
            // If the process is suspended resume it

            if (processWatcher.isSuspended)
            {
               // Re init the perf counter since the process was suspended
               processWatcher.ProcessorTimePerc.NextValue();
               _log.Debug(f => f("Resume {0} {1}", processWatcher.Command.FilePath, processWatcher.Command.Arguments));
               uint res = NtResumeProcess(processWatcher.Process.Handle);
               if (res == 0)
               {
                  processWatcher.isSuspended = false;
               }
               else
               {
                  // Something bad happended so remove this watcher
                  this._miningProcesses.RemoveAt(i);
               }
            }
            else
            {
               float procTimePerc = processWatcher.ProcessorTimePerc.NextValue();
               _log.Debug(f => f("procTimePerc={0}", procTimePerc));
               totalCpuUsage += procTimePerc;
            }
            //}
         }

         int nextInterval = BASE_SLEEP;

         _log.Debug(f => f("totalCpuUsage={0} ; _maxCpuUsagePercetage={1}", totalCpuUsage, _maxCpuUsagePercetage));

         // If max allowed cpu usage has been reached
         if (totalCpuUsage > this._maxCpuUsagePercetage)
         {
            for (int i = this._miningProcesses.Count; i-- > 0; )
            {
               ProcessWrapper processWatcher = this._miningProcesses[i];
               //// Check if the process has exited
               //if (processWatcher.Process.HasExited)
               //{
               //   // Remove this process watcher from the watch list
               //   this._watchList.RemoveAt(i);
               //}
               //else
               //{
               // Since some process watchers can already be suspended we need to check the state
               if (!processWatcher.isSuspended)
               {
                  // Suspend the process
                  _log.Debug(f => f("Suspend {0} {1}", processWatcher.Command.FilePath, processWatcher.Command.Arguments));
                  uint res = NtSuspendProcess(processWatcher.Process.Handle);
                  if (res == 0)
                  {
                     processWatcher.isSuspended = true;
                  }
                  else
                  {
                     // Something bad happended so remove this watcher                                
                     this._miningProcesses.RemoveAt(i);
                  }
               }
               //}
            }

            // Compute the time to wait in order to reach the given percentage
            // formula : TimeToWait = BASE * ((previous_percentage / wanted_percentage) - 1)
            nextInterval = Convert.ToInt32(BASE_SLEEP * ((totalCpuUsage / this._maxCpuUsagePercetage) - 1));
            if (nextInterval < 20)
            {
               nextInterval = 20;
            }
         }
         _log.Debug(f => f("nextInterval={0}", nextInterval));
         _sleepTime = nextInterval;
      }

      protected override void Dispose(bool disposing)
      {
         if (disposing)
         {
            Close();
         }

         base.Dispose(disposing);
      }

      /// <summary>
      /// The process-specific access rights.
      /// </summary>
      [Flags]
      public enum ProcessAccess : uint
      {
         /// <summary>
         /// Required to terminate a process using TerminateProcess.
         /// </summary>
         Terminate = 0x1,

         /// <summary>
         /// Required to create a thread.
         /// </summary>
         CreateThread = 0x2,

         /// <summary>
         /// Undocumented.
         /// </summary>
         SetSessionId = 0x4,

         /// <summary>
         /// Required to perform an operation on the address space of a process (see VirtualProtectEx and WriteProcessMemory).
         /// </summary>
         VmOperation = 0x8,

         /// <summary>
         /// Required to read memory in a process using ReadProcessMemory.
         /// </summary>
         VmRead = 0x10,

         /// <summary>
         /// Required to write to memory in a process using WriteProcessMemory.
         /// </summary>
         VmWrite = 0x20,

         /// <summary>
         /// Required to duplicate a handle using DuplicateHandle.
         /// </summary>
         DupHandle = 0x40,

         /// <summary>
         /// Required to create a process.
         /// </summary>
         CreateProcess = 0x80,

         /// <summary>
         /// Required to set memory limits using SetProcessWorkingSetSize.
         /// </summary>
         SetQuota = 0x100,

         /// <summary>
         /// Required to set certain information about a process, such as its priority class (see SetPriorityClass).
         /// </summary>
         SetInformation = 0x200,

         /// <summary>
         /// Required to retrieve certain information about a process, such as its token, exit code, and priority class (see OpenProcessToken, GetExitCodeProcess, GetPriorityClass, and IsProcessInJob).
         /// </summary>
         QueryInformation = 0x400,

         /// <summary>
         /// Undocumented.
         /// </summary>
         SetPort = 0x800,

         /// <summary>
         /// Required to suspend or resume a process.
         /// </summary>
         SuspendResume = 0x800,

         /// <summary>
         /// Required to retrieve certain information about a process (see QueryFullProcessImageName). A handle that has the PROCESS_QUERY_INFORMATION access right is automatically granted PROCESS_QUERY_LIMITED_INFORMATION.
         /// </summary>
         QueryLimitedInformation = 0x1000,

         /// <summary>
         /// Required to wait for the process to terminate using the wait functions.
         /// </summary>
         Synchronize = 0x100000
      }

      [DllImport("ntdll.dll")]
      internal static extern uint NtResumeProcess([In] IntPtr processHandle);

      [DllImport("ntdll.dll")]
      internal static extern uint NtSuspendProcess([In] IntPtr processHandle);

      [DllImport("kernel32.dll", SetLastError = true)]
      internal static extern IntPtr OpenProcess(
          ProcessAccess desiredAccess,
          bool inheritHandle,
          int processId);

      [DllImport("kernel32.dll", SetLastError = true)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static extern bool CloseHandle([In] IntPtr handle);

      public static void SuspendProcess(int processId)
      {
         IntPtr hProc = IntPtr.Zero;
         try
         {
            // Gets the handle to the Process
            hProc = OpenProcess(ProcessAccess.SuspendResume, false, processId);

            if (hProc != IntPtr.Zero)
            {
               NtSuspendProcess(hProc);
            }
         }
         finally
         {
            // Don't forget to close handle you created.
            if (hProc != IntPtr.Zero)
            {
               CloseHandle(hProc);
            }
         }
      }

      [DllImport("user32.dll")]
      static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

      [StructLayout(LayoutKind.Sequential)]
      struct LASTINPUTINFO
      {
         public static readonly int SizeOf = Marshal.SizeOf(typeof(LASTINPUTINFO));

         [MarshalAs(UnmanagedType.U4)]
         public UInt32 cbSize;
         [MarshalAs(UnmanagedType.U4)]
         public UInt32 dwTime;
      }
   }
}
