using CnabInsight.Domain.Validation;

namespace CnabInsight.UnitTests;

public class DocumentValidatorTests
{
    [Theory]
    [InlineData("52998224725", true)]
    [InlineData("52998224724", false)]
    [InlineData("11111111111", false)]
    [InlineData("5299822472", false)]
    public void Cpf(string cpf, bool valid) => DocumentValidator.IsValidCpf(cpf).Should().Be(valid);

    [Theory]
    [InlineData("11222333000181", true)]
    [InlineData("11222333000182", false)]
    [InlineData("00000000000000", false)]
    public void Cnpj(string cnpj, bool valid) => DocumentValidator.IsValidCnpj(cnpj).Should().Be(valid);
}
