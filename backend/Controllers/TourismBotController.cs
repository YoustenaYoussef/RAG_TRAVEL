using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChatBotApi.Application.Common.Interfaces;
using ChatBotApi.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ChatBotApi.Controllers;

[ApiController]
[Route("tourism-bot")]
public class TourismBotController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IEmbeddingService _embeddingService;
    private readonly IQdrantService _qdrantService;
    private readonly IPromptBuilder _promptBuilder;
    private readonly ILogger<TourismBotController> _logger;

    public TourismBotController(
        IHttpClientFactory httpClientFactory, 
        IConfiguration configuration,
        IEmbeddingService embeddingService,
        IQdrantService qdrantService,
        IPromptBuilder promptBuilder,
        ILogger<TourismBotController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _embeddingService = embeddingService;
        _qdrantService = qdrantService;
        _promptBuilder = promptBuilder;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { reply = "اكتب رسالة من فضلك." });
        }

        var apiKey = _configuration["Groq:ApiKey"] ?? Environment.GetEnvironmentVariable("GROQ_API_KEY");
        var model = _configuration["Groq:Model"] ?? "llama-3.3-70b-versatile";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return StatusCode(500, new { reply = "حدث خطأ في الإعدادات: مفتاح API غير متوفر." });
        }

        // RAG FLOW
        _logger.LogInformation("Processing tourism-bot Chat via RAG pipeline: {Message}", request.Message);

        float[] queryEmbedding;
        try
        {
            queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate query embedding in TourismBotController.");
            return StatusCode(500, new { reply = "حدث خطأ أثناء معالجة السؤال: فشل توليد الـ Vector للرسالة." });
        }

        List<DocumentChunk> contextChunks = new();
        try
        {
            var topK = int.TryParse(_configuration["RAG:TopK"], out var k) ? k : 5;
            contextChunks = await _qdrantService.SearchSimilarChunksAsync(queryEmbedding, topK);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Qdrant search failed in TourismBotController.");
            return StatusCode(500, new { reply = "حدث خطأ أثناء البحث في قاعدة المعرفة: Vector database غير متوفرة." });
        }

        var systemPrompt = _promptBuilder.BuildSystemPrompt(contextChunks);
        var userPrompt = _promptBuilder.BuildUserPrompt(request.Message);

        _logger.LogInformation("TourismBot retrieved {Count} chunks. System prompt length: {Len} characters.", 
            contextChunks.Count, systemPrompt.Length);

        // Build messages list
        var messages = new List<object>
        {
            new { role = "system", content = systemPrompt }
        };

        // Add previous history
        if (request.History != null)
        {
            foreach (var msg in request.History)
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }
        }

        // Add current user message
        messages.Add(new { role = "user", content = request.Message });

        var requestBody = new
        {
            model = model,
            messages = messages,
            temperature = 0.7,
            max_tokens = 1200,
            top_p = 0.9
        };

        try
        {
            var client = _httpClientFactory.CreateClient();
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            
            var jsonRequestBody = JsonSerializer.Serialize(requestBody);
            httpRequest.Content = new StringContent(jsonRequestBody, Encoding.UTF8, "application/json");

            var response = await client.SendAsync(httpRequest);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return StatusCode((int)response.StatusCode, new { reply = "حدث خطأ في الاتصال بالـ AI. جرب تاني بعد شوية." });
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<GroqResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            var botReply = data?.Choices?[0]?.Message?.Content ?? "عفواً، حدث خطأ في الرد.";

            var updatedHistory = new List<ChatMessage>();
            if (request.History != null)
            {
                updatedHistory.AddRange(request.History);
            }
            updatedHistory.Add(new ChatMessage { Role = "user", Content = request.Message });
            updatedHistory.Add(new ChatMessage { Role = "assistant", Content = botReply });

            return Ok(new ChatResponse
            {
                Reply = botReply,
                History = updatedHistory
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new { reply = "حدث خطأ غير متوقع. حاول مرة أخرى." });
        }
    }
}

public class ChatRequest
{
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("history")]
    public List<ChatMessage> History { get; set; } = new();
}

public class ChatMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
}

public class ChatResponse
{
    [JsonPropertyName("reply")]
    public string Reply { get; set; } = string.Empty;

    [JsonPropertyName("history")]
    public List<ChatMessage> History { get; set; } = new();
}

public class GroqResponse
{
    public List<GroqChoice>? Choices { get; set; }
}

public class GroqChoice
{
    public GroqMessage? Message { get; set; }
}

public class GroqMessage
{
    public string? Content { get; set; }
}
