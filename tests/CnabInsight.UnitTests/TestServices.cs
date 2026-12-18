using CnabInsight.Application;
using Microsoft.Extensions.DependencyInjection;

namespace CnabInsight.UnitTests;

internal static class TestServices
{
    public static ValidationService Validator() =>
        new ServiceCollection().AddCnabValidation().BuildServiceProvider().GetRequiredService<ValidationService>();
}
