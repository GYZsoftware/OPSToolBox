using System;
using System.Threading;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Session-wide single-instance guard. The mutex is acquired with WaitOne(0) so that it can
    /// also be released before "强制重启" launches a replacement instance.
    /// </summary>
    public static class SingleInstanceGuard
    {
        private const string MutexName = @"Local\OpsToolbox.SingleInstance";

        private static Mutex _mutex;
        private static bool _ownsMutex;

        public static bool TryAcquire()
        {
            if (_ownsMutex) return true;

            try
            {
                if (_mutex == null)
                {
                    _mutex = new Mutex(false, MutexName);
                }

                bool acquired;
                try
                {
                    acquired = _mutex.WaitOne(0, false);
                }
                catch (AbandonedMutexException)
                {
                    // The previous owner exited without releasing; ownership is transferred to us.
                    acquired = true;
                }

                _ownsMutex = acquired;
                return acquired;
            }
            catch
            {
                return false;
            }
        }

        public static void Release()
        {
            if (_mutex == null) return;

            if (_ownsMutex)
            {
                try { _mutex.ReleaseMutex(); } catch { /* best effort */ }
                _ownsMutex = false;
            }

            try { _mutex.Dispose(); } catch { /* best effort */ }
            _mutex = null;
        }
    }
}
