using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System;

public class TokenCounter
{
    private readonly HttpClient _httpClient;

    public TokenCounter(string baseUrl = "http://localhost:8001")
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
    }

    public TokenCounter(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<int> GetTokenCountAsync(string text)
    {
        try
        {
            var payload = new { text };
            var response = await _httpClient.PostAsJsonAsync("/count_tokens", payload);

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<Dictionary<string, int>>();
            return result?["tokens"] ?? 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[TokenCounter Error] {ex.Message}");
            return -1;
        }
    }
}