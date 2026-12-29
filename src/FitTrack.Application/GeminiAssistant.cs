using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using FitTrack.Domain;

namespace FitTrack.Application;

public sealed class GeminiAssistant(HttpClient? client = null)
{
    private static readonly HttpClient SharedClient = new() { Timeout = TimeSpan.FromSeconds(180) };
    public const string DefaultModel = "gemini-3.5-flash-lite";

    // Only messages created here may reach the UI verbatim.
    private sealed class GeminiError(string message) : InvalidOperationException(message);

    public static string ErrorMessage(Exception error, CancellationToken userCancellation) => error switch
    {
        GeminiError known => known.Message,
        OperationCanceledException when userCancellation.IsCancellationRequested => "Analizi iptal ettiniz.",
        TimeoutException or OperationCanceledException { InnerException: TimeoutException } =>
            "Gemini isteği zaman aşımına uğradı. Yanıt süresi doldu.",
        OperationCanceledException => "Gemini isteği tamamlanmadan iptal edildi.",
        HttpRequestException { StatusCode: { } status } => $"Gemini isteği başarısız (HTTP {(int)status}).",
        HttpRequestException => "Gemini ile bağlantı kurulamadı veya veri aktarımı kesildi.",
        _ => "Gemini analizi tamamlanamadı."
    };

    public static string ResolveModel(string? sessionModel = null)
    {
        var model = (sessionModel ?? Environment.GetEnvironmentVariable("GEMINI_MODEL"))?.Trim();
        if (!string.IsNullOrEmpty(model) && Regex.IsMatch(model, @"\A[a-zA-Z0-9][a-zA-Z0-9.-]*\z"))
            return model;
        if (sessionModel != null)
            throw new GeminiError("Gemini model adı geçersiz.");
        return DefaultModel;
    }

    public static string BuildPrompt(Dashboard totals) =>
        "Bir spor salonu işletmesi için aşağıdaki anonim toplamları Türkçe analiz et. " +
        "Üç kısa işletme önerisi sun. Veriden çıkarılamayan sonuçları belirt. " +
        "Kişisel veya tıbbi öneri verme. Tutarlar TL, gelir tüm zamanların tahsilatı, yaklaşan bitişler 7 gün içindir.\n" +
        JsonSerializer.Serialize(totals);

    public async Task<string> AnalyzeAsync(Dashboard totals, string? sessionKey = null, string? sessionModel = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = sessionKey ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        var model = ResolveModel(sessionModel);
        if (string.IsNullOrWhiteSpace(key))
            throw new GeminiError("Gemini ayarlarından API anahtarınızı girin.");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent");
        request.Headers.Add("x-goog-api-key", key);
        request.Content = JsonContent.Create(new { contents = new[] { new { parts = new[] { new { text = BuildPrompt(totals) } } } } });
        using var response = await (client ?? SharedClient).SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new GeminiError($"Gemini isteği başarısız (HTTP {(int)response.StatusCode}).");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (!json.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            throw new GeminiError("Gemini analiz yanıtı üretmedi.");
        var candidate = candidates[0];
        if (!candidate.TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts))
            throw new GeminiError("Gemini yanıtı metin içermiyor.");
        string text = string.Join(Environment.NewLine, parts.EnumerateArray().Where(p => !p.TryGetProperty("thought", out var thought) || !thought.GetBoolean())
            .Where(p => p.TryGetProperty("text", out _)).Select(p => p.GetProperty("text").GetString()));
        if (string.IsNullOrWhiteSpace(text)) throw new GeminiError("Gemini yanıtı boş.");
        return text;
    }
}
