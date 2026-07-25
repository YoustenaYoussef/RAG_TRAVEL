using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ChatBotApi.Application.Common.DTOs;
using ChatBotApi.Application.Common.Interfaces;
using ChatBotApi.Domain.Entities;
using ChatBotApi.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ChatBotApi.Application.Features.Chat.Commands.SendMessage;

public record SendMessageCommand(Guid ConversationId, string UserId, string Message) : IRequest<ConversationDto>;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, ConversationDto>
{
    private readonly IChatRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAIProvider _aiProvider;
    private readonly IConfiguration _configuration;
    private readonly IEmbeddingService _embeddingService;
    private readonly IQdrantService _qdrantService;
    private readonly IPromptBuilder _promptBuilder;
    private readonly ChatDbContext _context;
    private readonly ILogger<SendMessageCommandHandler> _logger;

    public SendMessageCommandHandler(
        IChatRepository repository, 
        IUnitOfWork unitOfWork, 
        IAIProvider aiProvider, 
        IConfiguration configuration,
        IEmbeddingService embeddingService,
        IQdrantService qdrantService,
        IPromptBuilder promptBuilder,
        ChatDbContext context,
        ILogger<SendMessageCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _aiProvider = aiProvider;
        _configuration = configuration;
        _embeddingService = embeddingService;
        _qdrantService = qdrantService;
        _promptBuilder = promptBuilder;
        _context = context;
        _logger = logger;
    }

    public async Task<ConversationDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repository.GetByIdAsync(request.ConversationId, request.UserId, cancellationToken);
        if (conversation == null)
        {
            throw new KeyNotFoundException("المحادثة غير موجودة أو لا تملك صلاحية الوصول إليها.");
        }

        var userMsg = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "user",
            Content = request.Message,
            CreatedAt = DateTime.UtcNow
        };
        conversation.Messages.Add(userMsg);
        await _repository.AddMessageAsync(userMsg, cancellationToken);

        if (conversation.Title == "محادثة جديدة")
        {
            var cleanText = request.Message.Trim();
            conversation.Title = cleanText.Length > 25 ? cleanText.Substring(0, 22) + "..." : cleanText;
        }

        var history = conversation.Messages
            .Where(m => m.Id != userMsg.Id)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ChatMessageDto
            {
                Role = m.Role,
                Content = m.Content
            })
            .ToList();

        // RAG FLOW
        _logger.LogInformation("Processing SendMessage message via RAG pipeline: {Message}", request.Message);

        List<DocumentChunk> contextChunks = new();
        try
        {
            if (await _qdrantService.IsHealthyAsync())
            {
                var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(request.Message);
                var topK = int.TryParse(_configuration["RAG:TopK"], out var k) ? k : 5;
                contextChunks = await _qdrantService.SearchSimilarChunksAsync(queryEmbedding, topK);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Qdrant vector search was unavailable or failed. Using direct SQL Server knowledge fallback.");
        }

        // Fallback to direct SQL query if Qdrant returned 0 chunks
        if (contextChunks == null || contextChunks.Count == 0)
        {
            _logger.LogInformation("No chunks returned from Qdrant. Fetching fallback knowledge chunks directly from SQL database.");
            contextChunks = await GetSqlFallbackChunksAsync(request.Message, cancellationToken);
        }

        // STRICT CHECK: If no relevant data exists in the database for the user query, refuse immediately without calling LLM!
        if (contextChunks == null || contextChunks.Count == 0)
        {
            _logger.LogInformation("No matching data found in database. Returning instant refusal message.");
            var fallbackContent = "عفواً، لا يمكنني العثور على هذه المعلومات في قاعدة المعرفة الخاصة بي.";
            
            var refusalMsg = new ConversationMessage
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                Role = "assistant",
                Content = fallbackContent,
                CreatedAt = DateTime.UtcNow
            };
            conversation.Messages.Add(refusalMsg);
            await _repository.AddMessageAsync(refusalMsg, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new ConversationDto
            {
                Id = conversation.Id,
                Title = conversation.Title,
                CreatedAt = conversation.CreatedAt,
                Messages = conversation.Messages
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new ChatMessageDto
                    {
                        Role = m.Role,
                        Content = m.Content
                    })
                    .ToList()
            };
        }

        var systemPrompt = _promptBuilder.BuildSystemPrompt(contextChunks);
        var userPrompt = _promptBuilder.BuildUserPrompt(request.Message);

        _logger.LogInformation("Retrieved context size: {Count} chunks. Built System Prompt length: {Len} characters.", 
            contextChunks.Count, systemPrompt.Length);

        _logger.LogInformation("Sending RAG prompt to LLM.");
        var aiResponse = await _aiProvider.GetChatCompletionAsync(systemPrompt, history, userPrompt, cancellationToken);
        _logger.LogInformation("LLM Response received (length: {Len}).", aiResponse.Length);

        var assistantMsg = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = aiResponse,
            CreatedAt = DateTime.UtcNow
        };
        conversation.Messages.Add(assistantMsg);
        await _repository.AddMessageAsync(assistantMsg, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ConversationDto
        {
            Id = conversation.Id,
            Title = conversation.Title,
            CreatedAt = conversation.CreatedAt,
            Messages = conversation.Messages
                .OrderBy(m => m.CreatedAt)
                .Select(m => new ChatMessageDto
                {
                    Role = m.Role,
                    Content = m.Content
                })
                .ToList()
        };
    }

    private async Task<List<DocumentChunk>> GetSqlFallbackChunksAsync(string userMessage, CancellationToken cancellationToken)
    {
        var chunks = new List<DocumentChunk>();
        var query = userMessage.ToLower();

        var cities = await _context.Cities.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var c in cities)
        {
            if (IsMatch(query, c.Name, c.Country, c.Description))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = c.Id.ToString(),
                    EntityId = c.Id.ToString(),
                    EntityType = "City",
                    Content = $"City: {c.Name}, Country: {c.Country}. Description: {c.Description}",
                    City = c.Name,
                    Country = c.Country,
                    Source = "SQL Server Database"
                });
            }
        }

        var hotels = await _context.Hotels.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var h in hotels)
        {
            if (IsMatch(query, h.Name, h.City, h.Country, h.Description, h.Address))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = h.Id.ToString(),
                    EntityId = h.Id.ToString(),
                    EntityType = "Hotel",
                    Content = $"Hotel Name: {h.Name}. Address: {h.Address}. Rating: {h.Rating}. Description: {h.Description}. Location: {h.City}, {h.Country}.",
                    City = h.City,
                    Country = h.Country,
                    Source = "SQL Server Database"
                });
            }
        }

        var restaurants = await _context.Restaurants.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var r in restaurants)
        {
            if (IsMatch(query, r.Name, r.CuisineType, r.City, r.Country, r.Description))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = r.Id.ToString(),
                    EntityId = r.Id.ToString(),
                    EntityType = "Restaurant",
                    Content = $"Restaurant Name: {r.Name}. Cuisine: {r.CuisineType}. Address: {r.Address}. Rating: {r.Rating}. Description: {r.Description}. Location: {r.City}, {r.Country}.",
                    City = r.City,
                    Country = r.Country,
                    Source = "SQL Server Database"
                });
            }
        }

        var attractions = await _context.Attractions.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var a in attractions)
        {
            if (IsMatch(query, a.Name, a.Location, a.City, a.Country, a.Description))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = a.Id.ToString(),
                    EntityId = a.Id.ToString(),
                    EntityType = "Attraction",
                    Content = $"Attraction Name: {a.Name}. Location: {a.Location}. Entry Fee: {a.EntryFee} USD. Description: {a.Description}. City: {a.City}, Country: {a.Country}.",
                    City = a.City,
                    Country = a.Country,
                    Source = "SQL Server Database"
                });
            }
        }

        var visas = await _context.VisaInfos.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var v in visas)
        {
            if (IsMatch(query, v.Country, v.Requirements))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = v.Id.ToString(),
                    EntityId = v.Id.ToString(),
                    EntityType = "VisaInfo",
                    Content = $"Visa Type/Country: {v.Country}. Requirements: {v.Requirements}. Processing Time: {v.ProcessingTime}. Fee: {v.Fee} USD.",
                    Country = v.Country,
                    Source = "SQL Server Database"
                });
            }
        }

        var destinations = await _context.Destinations.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var d in destinations)
        {
            if (IsMatch(query, d.Name, d.Country, d.Description))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = d.Id.ToString(),
                    EntityId = d.Id.ToString(),
                    EntityType = "Destination",
                    Content = $"Destination: {d.Name}, Country: {d.Country}. Best Time to Visit: {d.BestTimeToVisit}. Description: {d.Description}",
                    Country = d.Country,
                    Source = "SQL Server Database"
                });
            }
        }

        return chunks;
    }

    private bool IsMatch(string userQuery, params string[] fields)
    {
        var cleanQuery = userQuery.ToLower();
        var queryWords = cleanQuery.Split(' ', ',', '.', '-', ':', '/', '(', ')', '؟', '?');

        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field)) continue;
            var cleanField = field.ToLower();

            foreach (var qWord in queryWords)
            {
                if (qWord.Length < 3) continue;
                if (qWord == "أين" || qWord == "كيف" || qWord == "أخبرني" || qWord == "ماذا" || qWord == "حدثني" || qWord == "اقترح" || qWord == "أبحث" || qWord == "عن") continue;

                if (cleanField.Contains(qWord))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
