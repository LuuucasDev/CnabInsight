using CnabInsight.Application.Explanations;
using CnabInsight.Application.Parsing;
using CnabInsight.Infrastructure.Ai;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace CnabInsight.UnitTests;

public class ExplanationTests
{
    private readonly Application.ValidationService _validator = TestServices.Validator();

    private (ParsedFile, Domain.Validation.ValidationReport) BrokenFile()
    {
        var lines = new Cnab240Builder().WithBatch(10_000).BuildLines();
        lines[4] = Cnab240Builder.Set(lines[4], 24, "000000000000000001");
        return _validator.Validate(string.Join("\n", lines));
    }

    [Fact]
    public void Context_sent_to_the_llm_masks_names_and_documents()
    {
        var (file, report) = BrokenFile();

        var context = ExplanationContext.Build(file, report);

        context.Should().Contain("BATCH_TOTAL");
        context.Should().NotContain("FULANO").And.NotContain(Cnab240Builder.BeneficiaryCpf).And.NotContain("EMPRESA EXEMPLO");
    }

    [Fact]
    public async Task Rule_based_explainer_covers_every_issue_code()
    {
        var (file, report) = BrokenFile();

        var explanation = await new RuleBasedExplainer().ExplainAsync(file, report, TestContext.Current.CancellationToken);

        explanation.Source.Should().Be("rules");
        explanation.Items.Select(i => i.Code).Should().BeEquivalentTo(report.Issues.Select(i => i.Code).Distinct());
    }

    [Fact]
    public async Task Claude_explainer_returns_structured_output_from_the_model()
    {
        var (file, report) = BrokenFile();
        var json = """{"summary":"Total do lote errado.","items":[{"code":"BATCH_TOTAL","lines":[5],"whatIsWrong":"x","likelyCause":"y","howToFix":"z"}],"source":"model"}""";
        var chat = new StubChatClient(json);

        var explanation = await new ClaudeIssueExplainer(chat, new RuleBasedExplainer(), NullLogger<ClaudeIssueExplainer>.Instance)
            .ExplainAsync(file, report, TestContext.Current.CancellationToken);

        explanation.Source.Should().Be("claude");
        explanation.Items.Should().ContainSingle(i => i.Code == "BATCH_TOTAL");
        chat.LastMessages.Should().Contain(m => m.Role == ChatRole.System && m.Text.Contains("Não invente problemas"));
    }

    [Fact]
    public async Task Claude_explainer_falls_back_to_rules_when_the_model_fails()
    {
        var (file, report) = BrokenFile();

        var explanation = await new ClaudeIssueExplainer(new StubChatClient(null), new RuleBasedExplainer(), NullLogger<ClaudeIssueExplainer>.Instance)
            .ExplainAsync(file, report, TestContext.Current.CancellationToken);

        explanation.Source.Should().Be("rules");
    }

    private sealed class StubChatClient(string? response) : IChatClient
    {
        public IReadOnlyList<ChatMessage> LastMessages { get; private set; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            LastMessages = messages.ToList();
            return response is null
                ? throw new HttpRequestException("Anthropic API unavailable")
                : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, response)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }
}
