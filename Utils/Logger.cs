using System;
using System.Threading;

namespace SistemskoProjekat.Utils
{
    public static class Logger
    {
        private static readonly object _lock = new object();

        //thread-safe logovanje koriscenjem locka
        public static void Log(string message)
        {
            lock (_lock)
            {
                string logLine = $"[{DateTime.Now:HH:mm:ss}] [Thread {Thread.CurrentThread.ManagedThreadId}] {message}";
                Console.WriteLine(logLine);
            }
        }
    }
}