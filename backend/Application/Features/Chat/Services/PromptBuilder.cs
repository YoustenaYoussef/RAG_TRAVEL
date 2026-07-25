using System;
using System.Collections.Generic;
using System.Text;
using ChatBotApi.Application.Common.Interfaces;
using ChatBotApi.Domain.Entities;

namespace ChatBotApi.Application.Features.Chat.Services;

public class PromptBuilder : IPromptBuilder
{
    public string BuildSystemPrompt(List<DocumentChunk> contextChunks)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are Safarni AI, an intelligent travel assistant.");
        sb.AppendLine("CRITICAL RULE: You MUST answer in Arabic ONLY, regardless of the language the user uses.");
        sb.AppendLine("CRITICAL RULE: You are strictly FORBIDDEN from using any external knowledge, general training data, or facts not explicitly stated in the provided Context below.");
        sb.AppendLine("If the answer to the user's question is not explicitly written in the provided Context, you MUST reply ONLY with:");
        sb.AppendLine("\"عفواً، لا يمكنني العثور على هذه المعلومات في قاعدة المعرفة الخاصة بي.\"");
        sb.AppendLine("Never make up facts or use outside knowledge under any circumstances.");
        sb.AppendLine();
        sb.AppendLine("Context:");
        
        if (contextChunks == null || contextChunks.Count == 0)
        {
            sb.AppendLine("(No context provided)");
        }
        else
        {
            int index = 1;
            foreach (var chunk in contextChunks)
            {
                sb.AppendLine($"[Document {index}]");
                sb.AppendLine($"Entity Type: {chunk.EntityType}");
                sb.AppendLine($"Entity Id: {chunk.EntityId}");
                sb.AppendLine($"Source: {chunk.Source}");
                if (!string.IsNullOrWhiteSpace(chunk.City)) sb.AppendLine($"City: {chunk.City}");
                if (!string.IsNullOrWhiteSpace(chunk.Country)) sb.AppendLine($"Country: {chunk.Country}");
                sb.AppendLine($"Content: {chunk.Content}");
                sb.AppendLine();
                index++;
            }
        }

        return sb.ToString();
    }

    public string BuildUserPrompt(string question)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Question:");
        sb.AppendLine(question);
        sb.AppendLine();
        sb.Append("Answer:");
        return sb.ToString();
    }
}
