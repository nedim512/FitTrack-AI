using System.Net.Http.Json;
using System.Text.Json;
using FitTrack.Domain;

namespace FitTrack.Application;

public sealed class GeminiAssistant(HttpClient? client = null)
{
    private static readonly HttpClient SharedClient = new() { Timeout = TimeSpan.FromSeconds(60) };

    public static string BuildPrompt(Dashboard totals) =>
        "Bir spor salonu işletmesi için aşağıdaki anonim toplamları Türkçe analiz et. " +
        "Üç kısa işletme önerisi sun. Veriden çıkarılamayan sonuçları belirt. " +
        "Kişisel veya tıbbi öneri verme. Tutarlar TL, gelir tüm zamanların tahsilatı, yaklaşan bitişler 7 gün içindir.\n" +
        JsonSerializer.Serialize(totals);

    public async Task<string> AnalyzeAsync(Dashboard totals, string? sessionKey = null, string? sessionModel = null)
    {
        var key = sessionKey ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var model = sessionModel ?? Environment.GetEnvironmentVariable("GEMINI_MODEL");
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(model))
            throw new InvalidOperationException("GEMINI_API_KEY ve GEMINI_MODEL ortam değişkenlerini yapılandırın.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(model, "^[a-zA-Z0-9.-]+$"))
            throw new InvalidOperationException("Gemini model adı geçersiz.");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent");
        request.Headers.Add("x-goog-api-key", key);
        request.Content = JsonContent.Create(new { contents = new[] { new { parts = new[] { new { text = BuildPrompt(totals) } } } } });
        using var response = await (client ?? SharedClient).SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Gemini isteği başarısız (HTTP {(int)response.StatusCode}). Anahtar, model ve kotayı kontrol edin.");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!json.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            throw new InvalidOperationException("Gemini analiz yanıtı üretmedi.");
        var candidate = candidates[0];
        if (!candidate.TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts))
            throw new InvalidOperationException("Gemini yanıtı metin içermiyor.");
        string text = string.Join(Environment.NewLine, parts.EnumerateArray().Where(p => !p.TryGetProperty("thought", out var thought) || !thought.GetBoolean())
            .Where(p => p.TryGetProperty("text", out _)).Select(p => p.GetProperty("text").GetString()));
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException("Gemini yanıtı boş.");
        return text;
    }
}
