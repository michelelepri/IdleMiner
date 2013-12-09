namespace Service.Services
{
   #region using

   using System;
   using System.Collections.Generic;
   using System.Diagnostics;
   using System.Runtime.InteropServices;
   using System.Threading;
   using Common.Logging;
   using Service;

   #endregion
   public class ProcessManagerService : DisposableBaseClass
   {
      private static readonly ILog _log = LogManager.GetCurrentClassLogger();

      private Thread _thread;

      private bool _closing;
      private CommandConfig _commands;


      private List<ProcessStartInfoWrap> _miningProcesses;
      private readonly TimeSpan _startAfterDelay;

      public ProcessManagerService(int idleMinutes)
      {
         _startAfterDelay = new TimeSpan(0, idleMinutes, 0);
         _closing = false;
      }

      private List<ProcessStartInfoWrap> StartAll()
      {
         _log.Debug(f => f("StartAll"));
         List<ProcessStartInfoWrap> processiToStart = MinerExecutionProcessStartInfo();
         foreach (ProcessStartInfoWrap processStartInfo in processiToStart)
         {
            try
            {
               _log.Debug(f => f("Avvio: {0} {1}", processStartInfo.Command.FilePath, processStartInfo.Command.Arguments));
               Process start = Process.Start(processStartInfo.ProcessStartInfo);
               start.PriorityClass = processStartInfo.Command.ProcessPriority;

               processStartInfo.Process = start;
               processStartInfo.Job = new Job();
               processStartInfo.Job.AddProcess(start.Handle);
            }
            catch (Exception ex)
            {
               _log.Error(f => f("Errore all'avvio di: {0} {1}", processStartInfo.Command.FilePath, processStartInfo.Command.Arguments), ex);
            }
            //_miningProcess.OutputDataReceived += MiningProcessOnOutputDataReceived;
            //_miningProcess.BeginOutputReadLine();
         }
         return processiToStart;
      }
      private List<ProcessStartInfoWrap> MinerExecutionProcessStartInfo()
      {
         var list = new List<ProcessStartInfoWrap>();
         foreach (CommandConfig.CommandsRow command in _commands.Commands)
         {
            list.Add(CreaProcesso(command));
         }

         return list;
      }

      private static ProcessStartInfoWrap CreaProcesso(CommandConfig.CommandsRow command)
      {
         var processStartInfo = new ProcessStartInfo(command.FilePath, command.Arguments)
         {

            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            RedirectStandardOutput = true,
         };
         return new ProcessStartInfoWrap() { ProcessStartInfo = processStartInfo, Command = command };
      }

      public void Start(CommandConfig commands)
      {
         if (_commands != null)
         {
            return;
         }

         _log.Debug(f => f("Start"));

         _commands = commands;

         _thread = new Thread(StartThread);
         _thread.Start();
      }

      public void Close()
      {
         _log.Debug(f => f("Close"));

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
         _log.Debug(f => f("KillAll"));

         try
         {
            foreach (ProcessStartInfoWrap miningProcess in _miningProcesses)
            {
               miningProcess.Dispose();
            }
         }
         finally
         {
            _miningProcesses = null;
         }
      }

      private void StartThread()
      {
         try
         {
            _log.Debug(f => f("StartThread()"));

            while (!IsDisposed && !_closing)
            {
               _log.Debug(f => f("Tick"));
               try
               {
                  if (GetIdleTimeSpan() < _startAfterDelay)
                  {
                     _log.Debug(f => f("KillAll"));
                     KillAll();
                  }
                  else if (GetIdleTimeSpan() > _startAfterDelay && _miningProcesses == null)
                  {
                     _miningProcesses = StartAll();
                  }
               }
               catch (Exception ex)
               {
                  _log.Error(f => f("Errore durante il ciclo del thread"), ex);
               }

               Thread.Sleep(1000);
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

      public static TimeSpan GetIdleTimeSpan()
      {
         var lastInPut = new LastInputInfo();
         lastInPut.cbSize = (uint)Marshal.SizeOf(lastInPut);
         GetLastInputInfo(ref lastInPut);
         var ts = TimeSpan.FromMilliseconds(Environment.TickCount - lastInPut.dwTime);

         return ts;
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

      internal sealed class ProcessStartInfoWrap : DisposableBaseClass
      {
         public ProcessStartInfo ProcessStartInfo { get; set; }

         public CommandConfig.CommandsRow Command { get; set; }

         public Process Process { get; set; }

         public Job Job { get; set; }

         private void CloseProcess()
         {
            _log.Debug(f => f("Chiudo: {0} {1}", Process.StartInfo.FileName, Process.StartInfo.Arguments));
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

            CloseProcess();

            if (Process != null)
            {
               Process.Dispose();
               Process = null;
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
      }
      [DllImport("User32.dll")]
      private static extern bool GetLastInputInfo(ref LastInputInfo plii);
      internal struct LastInputInfo
      {
         public uint cbSize;
         public uint dwTime;
      }
   }
}
