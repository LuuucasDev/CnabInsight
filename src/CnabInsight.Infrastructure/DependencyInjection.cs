using Anthropic;
using Anthropic.Core;
using CnabInsight.Application.Explanations;
using CnabInsight.Infrastructure.Ai;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CnabInsight.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddClaudeExplainer(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AnthropicOptions>()
            .Bind(configuration.GetSection(AnthropicOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<RuleBasedExplainer>();

        var options = configuration.GetSection(AnthropicOptions.Section).Get<AnthropicOptions>() ?? new AnthropicOptions();
        if (!options.Enabled)
        {
            // Demo mode: anyone can clone and run the project without an API key.
            services.AddSingleton<IIssueExplainer>(sp => sp.GetRequiredService<RuleBasedExplainer>());
            return services;
        }

        services.AddSingleton<IAnthropicClient>(sp =>
        {
            var o = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value;
            return new AnthropicClient(new ClientOptions { ApiKey = o.ApiKey, Timeout = TimeSpan.FromSeconds(o.TimeoutSeconds), MaxRetries = 2 });
        });

        services.AddChatClient(sp =>
        {
            var o = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value;
            return sp.GetRequiredService<IAnthropicClient>().AsIChatClient(o.Model, o.MaxTokens);
        })
        .UseLogging()
        .UseOpenTelemetry(sourceName: "CnabInsight.AI", configure: c => c.EnableSensitiveData = false);

        services.AddSingleton<IIssueExplainer, ClaudeIssueExplainer>();
        return services;
    }
}
