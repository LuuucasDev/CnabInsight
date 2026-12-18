using System.Text;
using CnabInsight.Application;
using CnabInsight.Application.Explanations;
using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CnabInsight.Api.Endpoints;

public static class ValidationEndpoints
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    public sealed record LayoutInfo(string Name, int LineLength, IReadOnlyList<string> Records);
    public sealed record ExplainedValidation(ValidationReport Report, Explanation Explanation);

    public static IEndpointRouteBuilder MapValidationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1").WithTags("CNAB");

        group.MapGet("/layouts", () => CnabParser.SupportedLayouts
                .Select(l => new LayoutInfo(l.Name, l.LineLength, l.Records.Select(r => $"{r.Code} — {r.Name}").ToList())))
            .WithSummary("Lists the supported CNAB layouts.");

        group.MapPost("/validations", ValidateAsync)
            .DisableAntiforgery()
            .WithSummary("Validates a CNAB 240/400 file (deterministic rules only, no AI).");

        group.MapPost("/validations/explain", ExplainAsync)
            .DisableAntiforgery()
            .RequireRateLimiting("ai")
            .WithSummary("Validates the file and asks Claude to explain each problem in Portuguese.");

        return app;
    }

    private static async Task<Results<Ok<ValidationReport>, ProblemHttpResult>> ValidateAsync(IFormFile file, ValidationService service, CancellationToken ct)
    {
        var (content, problem) = await ReadAsync(file, ct);
        if (problem is not null) return problem;
        try
        {
            return TypedResults.Ok(service.Validate(content!).Report);
        }
        catch (UnsupportedLayoutException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity, title: "Layout não suportado");
        }
    }

    private static async Task<Results<Ok<ExplainedValidation>, ProblemHttpResult>> ExplainAsync(IFormFile file, ValidationService service, IIssueExplainer explainer, CancellationToken ct)
    {
        var (content, problem) = await ReadAsync(file, ct);
        if (problem is not null) return problem;
        try
        {
            var (parsed, report) = service.Validate(content!);
            var explanation = await explainer.ExplainAsync(parsed, report, ct);
            return TypedResults.Ok(new ExplainedValidation(report, explanation));
        }
        catch (UnsupportedLayoutException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity, title: "Layout não suportado");
        }
    }

    private static async Task<(string? Content, ProblemHttpResult? Problem)> ReadAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
            return (null, TypedResults.Problem("O arquivo enviado está vazio.", statusCode: StatusCodes.Status400BadRequest));
        if (file.Length > MaxFileSize)
            return (null, TypedResults.Problem("O arquivo excede 5 MB.", statusCode: StatusCodes.Status413PayloadTooLarge));

        // CNAB files are traditionally ISO-8859-1 (Latin-1) encoded.
        using var reader = new StreamReader(file.OpenReadStream(), Encoding.Latin1);
        return (await reader.ReadToEndAsync(ct), null);
    }
}
