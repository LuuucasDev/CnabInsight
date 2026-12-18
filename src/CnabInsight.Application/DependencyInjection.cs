using CnabInsight.Application.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace CnabInsight.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddCnabValidation(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IValidationRule, LineLengthRule>();
        services.AddSingleton<IValidationRule, RecordTypeRule>();
        services.AddSingleton<IValidationRule, FieldFormatRule>();
        services.AddSingleton<IValidationRule, DocumentRule>();
        services.AddSingleton<IValidationRule, AmountRule>();
        services.AddSingleton<IValidationRule, Cnab240StructureRule>();
        services.AddSingleton<IValidationRule, Cnab400StructureRule>();
        services.AddSingleton<ValidationService>();
        return services;
    }
}
