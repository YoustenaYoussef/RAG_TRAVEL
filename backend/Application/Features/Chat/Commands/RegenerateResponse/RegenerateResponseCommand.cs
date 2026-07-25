using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ChatBotApi.Application.Common.DTOs;
using ChatBotApi.Application.Common.Interfaces;
using ChatBotApi.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ChatBotApi.Application.Features.Chat.Commands.RegenerateResponse;

public record RegenerateResponseCommand(Guid ConversationId, string UserId) : IRequest<ConversationDto>;

public class RegenerateResponseCommandHandler : IRequestHandler<RegenerateResponseCommand, ConversationDto>
{
    private readonly IChatRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAIProvider _aiProvider;
    private readonly IConfiguration _configuration;
    private readonly IEmbeddingService _embeddingService;
    private readonly IQdrantService _qdrantService;
    private readonly IPromptBuilder _promptBuilder;
    private readonly ILogger<RegenerateResponseCommandHandler> _logger;

    public RegenerateResponseCommandHandler(
        IChatRepository repository, 
        IUnitOfWork unitOfWork, 
        IAIProvider aiProvider, 
        IConfiguration configuration,
        IEmbeddingService embeddingService,
        IQdrantService qdrantService,
        IPromptBuilder promptBuilder,
        ILogger<RegenerateResponseCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _aiProvider = aiProvider;
        _configuration = configuration;
        _embeddingService = embeddingService;
        _qdrantService = qdrantService;
        _promptBuilder = promptBuilder;
        _logger = logger;
    }

    public async Task<ConversationDto> Handle(RegenerateResponseCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repository.GetByIdAsync(request.ConversationId, request.UserId, cancellationToken);
        if (conversation == null)
        {
            throw new KeyNotFoundException("المحادثة غير موجودة أو لا تملك صلاحية الوصول إليها.");
        }

        var messages = conversation.Messages.OrderBy(m => m.CreatedAt).ToList();
        var lastUserMsg = messages.LastOrDefault(m => m.Role == "user");
        if (lastUserMsg == null)
        {
            throw new InvalidOperationException("لا توجد رسائل مستخدم لإعادة توليد الرد عليها.");
        }

        var messagesToRemove = messages.Where(m => m.CreatedAt > lastUserMsg.CreatedAt).ToList();
        foreach (var msg in messagesToRemove)
        {
            conversation.Messages.Remove(msg);
        }

        var history = conversation.Messages
            .Where(m => m.Id != lastUserMsg.Id)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ChatMessageDto
            {
                Role = m.Role,
                Content = m.Content
            })
            .ToList();

        // RAG FLOW
        _logger.LogInformation("Processing RegenerateResponse message via RAG pipeline: {Message}", lastUserMsg.Content);

        float[] queryEmbedding;
        try
        {
            queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(lastUserMsg.Content);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate query embedding for message: {Message}", lastUserMsg.Content);
            throw new InvalidOperationException("حدث خطأ أثناء معالجة السؤال: فشل توليد الـ Vector للرسالة.", ex);
        }

        List<DocumentChunk> contextChunks = new();
        try
        {
            var topK = int.TryParse(_configuration["RAG:TopK"], out var k) ? k : 5;
            contextChunks = await _qdrantService.SearchSimilarChunksAsync(queryEmbedding, topK);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Qdrant search failed for query.");
            throw new InvalidOperationException("حدث خطأ أثناء البحث في قاعدة المعرفة: Vector database غير متوفرة.", ex);
        }

        var systemPrompt = _promptBuilder.BuildSystemPrompt(contextChunks);
        var userPrompt = _promptBuilder.BuildUserPrompt(lastUserMsg.Content);

        _logger.LogInformation("Retrieved context size: {Count} chunks. Built System Prompt length: {Len} characters.", 
            contextChunks.Count, systemPrompt.Length);

        _logger.LogInformation("Sending RAG prompt to LLM.");
        var newResponse = await _aiProvider.GetChatCompletionAsync(systemPrompt, history, userPrompt, cancellationToken);
        _logger.LogInformation("LLM Response received (length: {Len}).", newResponse.Length);

        var newAssistantMsg = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = newResponse,
            CreatedAt = DateTime.UtcNow
        };
        conversation.Messages.Add(newAssistantMsg);
        await _repository.AddMessageAsync(newAssistantMsg, cancellationToken);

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
}
