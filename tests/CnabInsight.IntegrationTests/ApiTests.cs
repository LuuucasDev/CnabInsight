using System.Net;
using System.Net.Http.Json;
using System.Text;
using CnabInsight.UnitTests;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CnabInsight.IntegrationTests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static MultipartFormDataContent Upload(string content)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Encoding.Latin1.GetBytes(content)), "file", "remessa.rem");
        return form;
    }

    [Fact]
    public async Task Validate_returns_report_for_valid_file()
    {
        var response = await _client.PostAsync("/api/v1/validations", Upload(new Cnab240Builder().WithBatch(500).Build()), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>(TestContext.Current.CancellationToken);
        body!["isValid"].ToString().Should().Be("True");
    }

    [Fact]
    public async Task Explain_works_in_demo_mode_without_api_key()
    {
        var lines = new Cnab240Builder().WithBatch(500).BuildLines();
        lines[4] = Cnab240Builder.Set(lines[4], 18, "000009");

        var response = await _client.PostAsync("/api/v1/validations/explain", Upload(string.Join("\r\n", lines)), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        text.Should().Contain("BATCH_COUNT").And.Contain("\"source\":\"rules\"");
    }

    [Fact]
    public async Task Unsupported_file_returns_problem_details()
    {
        var response = await _client.PostAsync("/api/v1/validations", Upload("not a cnab file"), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Contain("Layout não suportado");
    }

    [Fact]
    public async Task Layouts_and_health_endpoints_respond()
    {
        (await _client.GetStringAsync("/api/v1/layouts", TestContext.Current.CancellationToken)).Should().Contain("CNAB 240").And.Contain("CNAB 400");
        (await _client.GetAsync("/health", TestContext.Current.CancellationToken)).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
