namespace CnabInsight.Domain.Layouts;

/// <summary>CNAB 400 — cobrança (boleto) remessa, layout comum aos grandes bancos.</summary>
public sealed class Cnab400Layout : LayoutSpec
{
    private static FieldSpec Sequence => new("Sequence", 395, 6, FieldType.Numeric, Required: true, Description: "Nº sequencial do registro no arquivo");

    public static readonly RecordSpec Header = new("0", "Header", RecordKind.FileHeader,
    [
        new("RecordType", 1, 1, FieldType.Numeric, Required: true, Expected: "0"),
        new("Operation", 2, 1, FieldType.Numeric, Required: true, Expected: "1", Description: "1 = remessa"),
        new("OperationLiteral", 3, 7, FieldType.Alphanumeric, Required: true, Expected: "REMESSA"),
        new("ServiceCode", 10, 2, FieldType.Numeric, Required: true, Expected: "01", Description: "01 = cobrança"),
        new("CompanyName", 47, 30, FieldType.Alphanumeric, Required: true, Sensitive: true),
        new("BankCode", 77, 3, FieldType.Numeric, Required: true),
        new("BankName", 80, 15, FieldType.Alphanumeric),
        new("GenerationDate", 95, 6, FieldType.ShortDate, Required: true, Description: "Data de gravação (DDMMAA)"),
        Sequence,
    ]);

    public static readonly RecordSpec Detail = new("1", "Detalhe (título)", RecordKind.Detail,
    [
        new("RecordType", 1, 1, FieldType.Numeric, Required: true, Expected: "1"),
        new("CompanyDocumentType", 2, 2, FieldType.Numeric, Required: true, Description: "01 = CPF, 02 = CNPJ"),
        new("CompanyDocument", 4, 14, FieldType.Numeric, Required: true, Sensitive: true),
        new("YourNumber", 38, 25, FieldType.Alphanumeric, Description: "Uso da empresa"),
        new("DueDate", 121, 6, FieldType.ShortDate, Required: true, Description: "Vencimento (DDMMAA)"),
        new("Amount", 127, 13, FieldType.Amount, Required: true, Description: "Valor do título"),
        new("IssueDate", 151, 6, FieldType.ShortDate, Required: true, Description: "Data de emissão (DDMMAA)"),
        new("PayerDocumentType", 219, 2, FieldType.Numeric, Required: true, Description: "01 = CPF, 02 = CNPJ"),
        new("PayerDocument", 221, 14, FieldType.Numeric, Required: true, Sensitive: true, Description: "CPF/CNPJ do pagador"),
        new("PayerName", 235, 40, FieldType.Alphanumeric, Required: true, Sensitive: true, Description: "Nome do pagador"),
        Sequence,
    ]);

    public static readonly RecordSpec Trailer = new("9", "Trailer", RecordKind.FileTrailer,
    [
        new("RecordType", 1, 1, FieldType.Numeric, Required: true, Expected: "9"),
        Sequence,
    ]);

    public override string Name => "CNAB 400 — Cobrança (remessa)";
    public override int LineLength => 400;
    public override IReadOnlyList<RecordSpec> Records => [Header, Detail, Trailer];

    public override RecordSpec? Identify(string line) => line.Length == 0 ? null : line[0] switch
    {
        '0' => Header,
        '1' => Detail,
        '9' => Trailer,
        _ => null,
    };

    public override string DescribeKey(string line) => line.Length == 0 ? "?" : line[0].ToString();

    public static readonly Cnab400Layout Instance = new();
}
