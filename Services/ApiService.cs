using System;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json.Linq;
using SistemskoProjekat.Utils;

namespace SistemskoProjekat.Services
{
    public class ApiService
    {
        private readonly HttpClient client;
        private readonly string baseUrl;

        public ApiService()
        {
            client = new HttpClient();
            baseUrl = "https://collectionapi.metmuseum.org/public/collection/v1/search";
        }

        public string FetchArtworksHtml(string query)
        {
            Logger.Log($"Slanje zahteva ka Met Museum API za upit: '{query}'...");
            string url = $"{baseUrl}?q={Uri.EscapeDataString(query)}";

            try
            {
                HttpResponseMessage response = client.GetAsync(url).Result;
                response.EnsureSuccessStatusCode();

                string responseBody = response.Content.ReadAsStringAsync().Result;
                
                JObject data = JObject.Parse(responseBody);
                
                //preuzimamo vrednosti tipa int
                int total = (int?)data["total"] ?? 0;

                if (total == 0)
                {
                    return $"<h1>Nema rezultata</h1><p>Nažalost, umetnička dela za upit '<b>{query}</b>' ne postoje.</p>";
                }

                //preuzimanje niza
                JArray? objectIds = data["objectIDs"] as JArray;
                int arrayCount = objectIds?.Count ?? 0;
                
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"<h1>Rezultati pretrage za: '{query}'</h1>");
                sb.AppendLine($"<p>Ukupno pronađeno: {total}</p>");
                sb.AppendLine("<ul>");

                int limit = Math.Min(20, arrayCount);
                for (int i = 0; i < limit; i++)
                {
                    sb.AppendLine($"<li>Artwork ID: {objectIds?[i]}</li>");
                }

                if (total > 20) sb.AppendLine("<li><i>... (prikazano prvih 20)</i></li>");
                sb.AppendLine("</ul>");

                return sb.ToString();
            }
            catch (Exception ex)
            {
                Logger.Log($"Greska prilikom pristupa API-u: {ex.Message}");
                return $"<h1>Greška servera</h1><p>Problem pri dohvatanju podataka: {ex.Message}</p>";
            }
        }
    }
}