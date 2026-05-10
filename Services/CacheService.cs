using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SistemskoProjekat.Utils;

namespace SistemskoProjekat.Services
{
    public class CacheService
    {
        private class CacheItem
        {
            public string Data { get; set; } = string.Empty;
            public DateTime LastAccessed { get; set; }
        }

        private readonly Dictionary<string, CacheItem> cache = new();
        private readonly HashSet<string> inProgress = new();

        //ReaderWriterLockSlim za kes koji ima vise citanja nego pisanja
        private readonly ReaderWriterLockSlim cacheLock = new ReaderWriterLockSlim();

        //lock samo za stampede
        private readonly object stampedeLock = new object();

        private const int MaxCacheSize = 50;

        public string GetOrFetch(string key, Func<string> fetchLogic)
        {
            //stampede zastita ako neka nit vec preuzima isti kljuc, ceka se
            lock (stampedeLock)
            {
                while (inProgress.Contains(key))
                {
                    Logger.Log($"CACHE STAMPEDE ZASTITA -> Nit ceka na '{key}'...");
                    Monitor.Wait(stampedeLock);
                }
            }

            //pokusaj citanja iz kesa, ReaderWriterLockSlim dozvoljava vise citaca istovremeno
            cacheLock.EnterReadLock();
            try
            {
                if (cache.TryGetValue(key, out CacheItem? item))
                {
                    item.LastAccessed = DateTime.Now;
                    Logger.Log($"CACHE HIT -> '{key}' (podatak preuzet iz kesa)");
                    return item.Data;
                }
            }
            finally
            {
                cacheLock.ExitReadLock();
            }

            //cache miss, ova nit preuzima zadatak
            Logger.Log($"CACHE MISS -> '{key}' (nit preuzima zadatak dohvatanja)");
            lock (stampedeLock)
            {
                inProgress.Add(key);
            }

            string? result = null;
            try
            {
                result = fetchLogic();
            }
            catch (Exception ex)
            {
                result = $"Greska: {ex.Message}";
            }
            finally
            {
                //upis u kes, moze da pise samo jedna nit
                cacheLock.EnterWriteLock();
                try
                {
                    if (cache.Count >= MaxCacheSize)
                    {
                        string lruKey = cache
                            .OrderBy(x => x.Value.LastAccessed)
                            .First().Key;
                        cache.Remove(lruKey);
                        Logger.Log($"CACHE EVICTION -> Uklonjen '{lruKey}' (LRU)");
                    }

                    cache[key] = new CacheItem
                    {
                        Data = result ?? "Greska",
                        LastAccessed = DateTime.Now
                    };
                }
                finally
                {
                    cacheLock.ExitWriteLock();
                }

                //niti koje cekaju se obavestavaju da je rezultat dostupan
                lock (stampedeLock)
                {
                    inProgress.Remove(key);
                    Monitor.PulseAll(stampedeLock);
                }
            }

            return result ?? "Greska";
        }
    }
}