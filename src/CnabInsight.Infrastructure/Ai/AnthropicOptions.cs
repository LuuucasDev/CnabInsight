using System.ComponentModel.DataAnnotations;

namespace CnabInsight.Infrastructure.Ai;

public sealed class AnthropicOptions
{
    public const string Section = "Anthropic";

    /// <summary>When empty the app runs in demo mode with the rule-based explainer.</summary>
    public string? ApiKey { get; set; }

    [Required]
    public string Model { get; set; } = "claude-sonnet-5-5";

    [Range(256, 16000)]
    public int MaxTokens { get; set; } = 2048;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 60;

    public bool Enabled => !string.IsNullOrWhiteSpace(ApiKey);
}
