namespace CnabInsight.Domain.Validation;

/// <summary>Check digit validation for Brazilian CPF (11 digits) and CNPJ (14 digits).</summary>
public static class DocumentValidator
{
    public static bool IsValidCpf(string digits)
    {
        if (digits.Length != 11 || !digits.All(char.IsAsciiDigit) || digits.Distinct().Count() == 1) return false;
        return CheckDigit(digits, 9, 10) == digits[9] - '0' && CheckDigit(digits, 10, 11) == digits[10] - '0';

        static int CheckDigit(string d, int count, int weightStart)
        {
            var sum = 0;
            for (var i = 0; i < count; i++) sum += (d[i] - '0') * (weightStart - i);
            var r = sum * 10 % 11;
            return r == 10 ? 0 : r;
        }
    }

    public static bool IsValidCnpj(string digits)
    {
        if (digits.Length != 14 || !digits.All(char.IsAsciiDigit) || digits.Distinct().Count() == 1) return false;
        int[] w1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] w2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        return CheckDigit(digits, w1) == digits[12] - '0' && CheckDigit(digits, w2) == digits[13] - '0';

        static int CheckDigit(string d, int[] weights)
        {
            var sum = 0;
            for (var i = 0; i < weights.Length; i++) sum += (d[i] - '0') * weights[i];
            var r = sum % 11;
            return r < 2 ? 0 : 11 - r;
        }
    }

    /// <summary>Validates a CNAB document field. CPF is right-aligned inside a 14-digit field.</summary>
    public static bool IsValid(string documentType, string field) => documentType.TrimStart('0') switch
    {
        "1" => IsValidCpf(field[^11..]),
        "2" => IsValidCnpj(field),
        _ => false,
    };
}
