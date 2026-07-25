using System.Collections.Generic;
using ChatBotApi.Domain.Entities;

namespace ChatBotApi.Application.Common.Interfaces;

public interface IPromptBuilder
{
    string BuildSystemPrompt(List<DocumentChunk> contextChunks);
    string BuildUserPrompt(string question);
}
