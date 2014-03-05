namespace Service
{
   using System.Diagnostics;

   public partial class CommandConfig
   {
      partial class CommandsDataTable
      {
      }
   
      partial class CommandsRow
      {
         /// <summary>
         /// Normal = 32,
         /// Idle = 64,
         /// High = 128,
         /// RealTime = 256,
         /// BelowNormal = 16384,
         /// AboveNormal = 32768,
         /// </summary>
         public ProcessPriorityClass ProcessPriority
         {
            get
            {
               return (ProcessPriorityClass)this.Priority;
            }
         }

      }
   }
}