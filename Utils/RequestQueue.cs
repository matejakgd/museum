using System.Collections.Generic;
using System.Net;
using System.Threading;

namespace SistemskoProjekat.Utils
{
    public class RequestQueue
    {
        private readonly Queue<HttpListenerContext> queue = new Queue<HttpListenerContext>();
        private readonly object queueLock = new object();
        private const int MaxQueueSize = 100;

        //metoda koju koristi glavna nit za dodavanje zahteva
        public void Enqueue(HttpListenerContext context)
        {
            lock (queueLock)
            {
                if (queue.Count >= MaxQueueSize)
                {
                    Logger.Log("Upozorenje: Red je pun! Odbacujem zahtev.");
                    context.Response.StatusCode = 503;
                    context.Response.Close();
                    return;
                }

                queue.Enqueue(context);
                //budimo jednu od worker niti koja ceka na Monitor.Wait
                Monitor.Pulse(queueLock);
            }
        }

        //metoda koju koriste worker niti za preuzimanje zahteva
        public HttpListenerContext Dequeue()
        {
            lock (queueLock)
            {
                while (queue.Count == 0)
                {
                    Monitor.Wait(queueLock);
                }
                return queue.Dequeue();
            }
        }
    }
}