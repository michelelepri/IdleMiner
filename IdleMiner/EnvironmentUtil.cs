using System;
using System.Diagnostics;

namespace IdleMiner
{
   #region using

   

   #endregion

   public static class EnvironmentUtil
   {
      #region GetUserID

      /// <summary>
      ///    Returns the name of the machine and the user name
      /// </summary>
      /// <example>
      ///    UserId()   'returns "\\Xanadu#KamalP"
      /// </example>
      /// <returns></returns>
// ReSharper disable UnusedMember.Global
      public static string GetUserId()
// ReSharper restore UnusedMember.Global
      {
         return Environment.MachineName + '#' + Environment.UserName;
      }

      #endregion

      #region GetTempDir

// ReSharper disable UnusedMember.Global
      public static string GetTempDir()
// ReSharper restore UnusedMember.Global
      {
         return Environment.GetEnvironmentVariable("TEMP");
      }

      #endregion

      #region SistemaOperativoXP

      /// <summary>
      ///    Ritorna se il sistema operativo su cui gira l'applicativo è XP
      /// </summary>
// ReSharper disable UnusedMember.Global
      public static bool SistemaOperativoXP
// ReSharper restore UnusedMember.Global
      {
         get { return (Environment.OSVersion.Version.Major == 5) && (Environment.OSVersion.Version.Minor == 1); }
      }

      #endregion

//      #region GetDomainRole

//      /// <summary>
//      ///    Returns the domain role
//      /// </summary>
//      /// <returns></returns>
//// ReSharper disable UnusedMember.Global
//      public static DomainRole GetDomainRole()
//// ReSharper restore UnusedMember.Global
//      {
//         using (ManagementObjectSearcher mos = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem"))
//         {
//            foreach (ManagementObject mo in mos.Get())
//            {
//               return (DomainRole) int.Parse(mo["DomainRole"].ToString());
//            }
//            return DomainRole.StandaloneWorkstation;
//         }
//      }

//      #endregion

      #region GetSystemUpTime

      /// <summary>
      ///    Returns a TimeSpan for the interval of time the system has been up.
      ///    Requires using System.Diagnostics;
      /// </summary>
      /// <returns></returns>
// ReSharper disable UnusedMember.Global
      public static TimeSpan GetSystemUpTime()
// ReSharper restore UnusedMember.Global
      {
         using (var pc = new PerformanceCounter("System", "System Up Time"))
         {
            pc.NextValue();
            return TimeSpan.FromSeconds(pc.NextValue());
         }
      }

      #endregion

      #region PathApplicazione

      /// <summary>
      ///    Torna il path disico dell'applicazione
      /// </summary>
      public static string PathApplicazione
      {
         get { return AppDomain.CurrentDomain.BaseDirectory.Replace('/', '\\'); }
      }

      #endregion
   }
}