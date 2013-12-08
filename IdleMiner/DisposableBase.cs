using System;
using System.ComponentModel;

namespace IdleMiner
{
   #region using

   

   #endregion
   /// <summary>
   /// Represents a basic disposable class.
   /// </summary>
   public abstract class DisposableBaseClass : IDisposable
   {
      #region Public Properties

      /// <summary>
      /// Gets a value indicating whether this instance is disposed.
      /// </summary>
      /// <value>
      ///     <c>true</c> if this instance is disposed; otherwise, <c>false</c>.
      /// </value>
      [Browsable(false)]
      // ReSharper disable UnusedMember.Global
      public bool IsDisposed
      // ReSharper restore UnusedMember.Global
      {
         get;
         private set;
      }

      #endregion Public Properties

      #region Constructors
      /// <summary>
      /// Initializes a new instance of the <see cref="DisposableBaseClass"/> class.
      /// </summary>
      // ReSharper disable EmptyConstructor
      protected DisposableBaseClass()
      // ReSharper restore EmptyConstructor
      {
      }

      /// <summary>
      /// Releases unmanaged resources and performs other cleanup operations before the
      /// <see cref="DisposableBaseClass"/> is reclaimed by garbage collection.
      /// </summary>
      ~DisposableBaseClass()
      {
         Dispose(false);
      }
      #endregion Constructors

      #region IDisposable Members

      private event EventHandler _Disposed;

      /// <summary>
      /// Occurs when this instance is disposed.
      /// </summary>
      // ReSharper disable EventNeverSubscribedTo.Global
      public event EventHandler Disposed
      // ReSharper restore EventNeverSubscribedTo.Global
      {
         add
         {
            _Disposed += value;
         }
         remove
         {
            _Disposed -= value;
         }
      }

      /// <summary>
      /// Releases unmanaged and - optionally - managed resources
      /// </summary>
      public void Dispose()
      {
         if (!IsDisposed)
         {
            this.Dispose(true);
            GC.SuppressFinalize(this);
         }
      }

      /// <summary>
      /// Releases unmanaged and - optionally - managed resources
      /// </summary>
      /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
      protected virtual void Dispose(bool disposing)
      {
         try
         {
            if (disposing)
            {
               EventHandler handler = _Disposed;
               if (handler != null)
               {
                  handler(this, EventArgs.Empty);
               }
            }
         }
         finally
         {
            IsDisposed = true;
         }
      }
      #endregion IDisposable Members

      /// <summary>
      ///    <para>
      ///        Checks if the instance has been disposed of, and if it has, throws an <see cref="ObjectDisposedException"/>; otherwise, does nothing.
      ///    </para>
      /// </summary>
      /// <exception cref="ObjectDisposedException">
      ///    The instance has been disposed of.
      ///    </exception>
      ///    <remarks>
      ///    <para>
      ///        Derived classes should call this method at the start of all methods and properties that should not be accessed after a call to <see cref="Dispose()"/>.
      ///    </para>
      /// </remarks>
      // ReSharper disable UnusedMember.Global
      protected void CheckDisposed()
      // ReSharper restore UnusedMember.Global
      {
         if (IsDisposed)
         {
            string typeName = GetType().FullName;

            // TODO: You might want to move the message string into a resource file
            throw new ObjectDisposedException(
                 typeName,
                 String.Format(System.Globalization.CultureInfo.InvariantCulture,
                      "Cannot access a disposed {0}.",
                      typeName));
         }
      }
   }

   ///// <summary>
   ///// Classe astratta che implementa l'interfaccia IDisposable e il distruttore secondo quanto
   ///// suggerito dalla MS: da usare solo se prevede di usare risorse UnManager!!!
   ///// </summary>
   //public abstract class DisposableBaseClass : IDisposable
   //{
   //   /// <summary>
   //   /// Ditruttore
   //   /// </summary>
   //   ~DisposableBaseClass()
   //   {
   //      Dispose(false);

   //   }

   //   /// <summary>
   //   /// Implementazione dell'iterfaccia IDisposable
   //   /// </summary>
   //   public virtual void Dispose()
   //   {
   //      Dispose(true);
   //      GC.SuppressFinalize(this);
   //   }

   //   /// <summary>
   //   /// Metodo da overridare per implementare le "pulizie"
   //   /// </summary>
   //   /// <param name="disposing"></param>
   //   protected virtual void Dispose(bool disposing)
   //   {
   //   }
   //}
}
