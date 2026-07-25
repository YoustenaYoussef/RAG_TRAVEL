using System;

namespace ChatBotApi.Domain.Entities;

public class VisaInfo
{
    public Guid Id { get; set; }
    public string Country { get; set; } = string.Empty;
    public string Requirements { get; set; } = string.Empty;
    public string ProcessingTime { get; set; } = string.Empty;
    public decimal Fee { get; set; }
}
