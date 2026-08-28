using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using TicketApp.Data;

namespace TicketApp.Client
{
    public class ApiClient
    {
        private readonly HttpClient _client;

        // 1. The static variable that memorizes the URL across the whole app
        private static readonly string _baseUrl;

        // 2. The static constructor that reads the config file EXACTLY once
        static ApiClient()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    using var doc = JsonDocument.Parse(json);
                    _baseUrl = doc.RootElement.GetProperty("ApiBaseUrl").GetString() ?? "http://localhost:5000/";
                }
                else
                {
                    _baseUrl = "http://localhost:5000/"; // Safe fallback
                }
            }
            catch
            {
                _baseUrl = "http://localhost:5000/"; // Safe fallback if JSON is corrupted
            }
        }

        public string JwtToken => UserSession.Token;

        // 3. Parameterless constructor that uses the static URL
        public ApiClient()
        {
            _client = new HttpClient { BaseAddress = new Uri(_baseUrl) };
        }

        // Centralized method to grab the token and attach it to the header
        private void AttachBearerToken()
        {
            if (!string.IsNullOrEmpty(UserSession.Token))
            {
                _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", UserSession.Token);
            }
        }

        // Generic method to GET JSON data from the API
        public async Task<T?> GetAsync<T>(string endpoint)
        {
            AttachBearerToken();
            return await _client.GetFromJsonAsync<T>(endpoint);
        }

        // Generic method to POST JSON data to the API
        public async Task<HttpResponseMessage> PostAsync<T>(string endpoint, T data)
        {
            AttachBearerToken();
            return await _client.PostAsJsonAsync(endpoint, data);
        }

        // NEW: Method to GET raw string data (Fixes the CS1061 Error)
        public async Task<string> GetStringAsync(string endpoint)
        {
            AttachBearerToken();
            return await _client.GetStringAsync(endpoint);
        }

        // NEW: Generic method to DELETE data from the API
        public async Task<HttpResponseMessage> DeleteAsync(string endpoint)
        {
            AttachBearerToken();
            return await _client.DeleteAsync(endpoint);
        }
    }
}