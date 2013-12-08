namespace IdleMiner
{
   #region using

   using System;
   using System.Globalization;
   using System.Reflection;
   using System.Runtime.InteropServices;
   using System.Security.AccessControl;
   using System.Security.Principal;
   using System.Threading;

   #endregion
   public class SingleGlobalInstance : IDisposable
   {
      public bool _hasHandle = false;
      Mutex _mutex;

      private void InitMutex()
      {
         string appGuid = ((GuidAttribute)Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(GuidAttribute), false).GetValue(0)).Value.ToString(CultureInfo.InvariantCulture);
         string mutexId = string.Format("Global\\{{{0}}}", appGuid);
         _mutex = new Mutex(false, mutexId);

         var allowEveryoneRule = new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.FullControl, AccessControlType.Allow);
         var securitySettings = new MutexSecurity();
         securitySettings.AddAccessRule(allowEveryoneRule);
         _mutex.SetAccessControl(securitySettings);
      }

      public SingleGlobalInstance(int TimeOut)
      {
         InitMutex();
         try
         {
            _hasHandle = _mutex.WaitOne(TimeOut <= 0 ? Timeout.Infinite : TimeOut, false);

            if (! _hasHandle)
            {
               throw new TimeoutException("Timeout waiting for exclusive access on SingleInstance");
            }
         }
         catch (AbandonedMutexException)
         {
            _hasHandle = true;
         }
      }

      /// <summary>
      /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
      /// </summary>
      /// <filterpriority>2</filterpriority>
      public void Dispose()
      {
         if (_mutex != null)
         {
            if (_hasHandle)
            {
               _mutex.ReleaseMutex();
            }
            _mutex.Dispose();
         }
      }
   }
}
