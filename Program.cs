using System;
using System.Net;
using System.Text;
using System.Threading;
using SistemskoProjekat.Services;
using SistemskoProjekat.Utils;

namespace SistemskoProjekat
{
    internal class Program
    {
        private const string url = "http://localhost:5050/";
        private const int workerThreadCount = 5;

        static void Main(string[] args)
        {
            Logger.Log("Pokretanje Web servera...");

            RequestQueue requestQueue = new RequestQueue();
            CacheService cacheService = new CacheService();
            ApiService apiService = new ApiService();

            Thread[] workers = new Thread[workerThreadCount];
            for (int i = 0; i < workerThreadCount; i++)
            {
                int index = i;
                workers[i] = new Thread(() => WorkerLoop(requestQueue, cacheService, apiService))
                {
                    Name = $"Worker-{index + 1}",
                    IsBackground = true
                };
                workers[i].Start();
            }

            HttpListener listener = new HttpListener();
            listener.Prefixes.Add(url);

            try
            {
                listener.Start();
                Logger.Log($"Server slusa na {url}...");
                Logger.Log("Primer poziva: http://localhost:5050/?q=sunflowers");

                while (true)
                {
                    HttpListenerContext context = listener.GetContext();

                    if (context.Request.Url != null && context.Request.Url.AbsolutePath.Contains("favicon.ico"))
                    {
                        context.Response.StatusCode = 404;
                        context.Response.Close();
                        continue;
                    }

                    string query = context.Request.Url?.Query ?? "";
                    Logger.Log($"Primljen HTTP zahtev: {query}");

                    requestQueue.Enqueue(context);
                }
            }
            catch (Exception e)
            {
                Logger.Log($"Kriticna greska: {e.Message}");
            }
            finally
            {
                listener.Stop();
            }
        }

        static void WorkerLoop(RequestQueue queue, CacheService cache, ApiService api)
        {
            while (true)
            {
                HttpListenerContext context = queue.Dequeue();
                Logger.Log($"Nit preuzela obradu zahteva.");

                try
                {
                    string? searchQuery = context.Request.QueryString["q"];
                    string responseBody;

                    if (string.IsNullOrWhiteSpace(searchQuery))
                    {
                        context.Response.StatusCode = 400;
                        responseBody = "<h1>Greska</h1><p>Nije prosledjen parametar za pretragu. Pokusajte: ?q=sunflowers</p>";
                    }
                    else
                    {
                        responseBody = cache.GetOrFetch(searchQuery!, () => api.FetchArtworksHtml(searchQuery!));
                        context.Response.StatusCode = 200;
                    }

                    byte[] buffer = Encoding.UTF8.GetBytes(responseBody);
                    context.Response.ContentType = "text/html; charset=utf-8";
                    context.Response.ContentLength64 = buffer.Length;
                    context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                }
                catch (Exception ex)
                {
                    Logger.Log($"Greska pri obradi zahteva: {ex.Message}");
                    context.Response.StatusCode = 500;
                }
                finally
                {
                    context.Response.OutputStream.Close();
                    context.Response.Close();
                }
            }
        }
    }
}