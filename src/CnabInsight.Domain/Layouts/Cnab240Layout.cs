namespace CnabInsight.Domain.Layouts;

/// <summary>FEBRABAN CNAB 240 — payments (segments A and B), version 10.x.</summary>
public sealed class Cnab240Layout : LayoutSpec
{
    private static FieldSpec Bank => new("BankCode", 1, 3, FieldType.Numeric, Required: true, Description: "Código do banco na compensação");
    private static FieldSpec Lot(string? expected = null) => new("Lot", 4, 4, FieldType.Numeric, Required: true, Expected: expected, Description: "Lote de serviço");
    private static FieldSpec Type(string code) => new("RecordType", 8, 1, FieldType.Numeric, Required: true, Expected: code, Description: "Tipo de registro");

    public static readonly RecordSpec FileHeader = new("0", "Header de arquivo", RecordKind.FileHeader,
    [
        Bank, Lot("0000"), Type("0"),
        new("CompanyDocumentType", 18, 1, FieldType.Numeric, Required: true, Description: "1 = CPF, 2 = CNPJ"),
        new("CompanyDocument", 19, 14, FieldType.Numeric, Required: true, Sensitive: true, Description: "CPF/CNPJ da empresa"),
        new("CompanyName", 73, 30, FieldType.Alphanumeric, Required: true, Sensitive: true, Description: "Nome da empresa"),
        new("BankName", 103, 30, FieldType.Alphanumeric, Description: "Nome do banco"),
        new("FileCode", 143, 1, FieldType.Numeric, Required: true, Description: "1 = remessa, 2 = retorno"),
        new("GenerationDate", 144, 8, FieldType.Date, Required: true, Description: "Data de geração do arquivo"),
        new("GenerationTime", 152, 6, FieldType.Numeric, Description: "Hora de geração (HHMMSS)"),
        new("FileSequence", 158, 6, FieldType.Numeric, Required: true, Description: "Número sequencial do arquivo (NSA)"),
        new("LayoutVersion", 164, 3, FieldType.Numeric, Required: true, Description: "Versão do layout do arquivo"),
    ]);

    public static readonly RecordSpec BatchHeader = new("1", "Header de lote", RecordKind.BatchHeader,
    [
        Bank, Lot(), Type("1"),
        new("Operation", 9, 1, FieldType.Alphanumeric, Required: true, Expected: "C", Description: "Tipo de operação (C = crédito)"),
        new("ServiceType", 10, 2, FieldType.Numeric, Required: true, Description: "Tipo de serviço"),
        new("PaymentMethod", 12, 2, FieldType.Numeric, Required: true, Description: "Forma de lançamento"),
        new("LayoutVersion", 14, 3, FieldType.Numeric, Required: true, Description: "Versão do layout do lote"),
        new("CompanyDocumentType", 18, 1, FieldType.Numeric, Required: true),
        new("CompanyDocument", 19, 14, FieldType.Numeric, Required: true, Sensitive: true),
        new("CompanyName", 73, 30, FieldType.Alphanumeric, Required: true, Sensitive: true),
    ]);

    public static readonly RecordSpec SegmentA = new("3A", "Detalhe segmento A", RecordKind.Detail,
    [
        Bank, Lot(), Type("3"),
        new("SequenceInLot", 9, 5, FieldType.Numeric, Required: true, Description: "Nº sequencial do registro no lote"),
        new("Segment", 14, 1, FieldType.Alphanumeric, Required: true, Expected: "A"),
        new("MovementType", 15, 1, FieldType.Numeric, Required: true, Description: "Tipo de movimento"),
        new("BeneficiaryBank", 21, 3, FieldType.Numeric, Required: true, Description: "Banco do favorecido"),
        new("BeneficiaryAgency", 24, 5, FieldType.Numeric, Required: true, Description: "Agência do favorecido"),
        new("BeneficiaryAccount", 30, 12, FieldType.Numeric, Required: true, Sensitive: true, Description: "Conta do favorecido"),
        new("BeneficiaryName", 44, 30, FieldType.Alphanumeric, Required: true, Sensitive: true, Description: "Nome do favorecido"),
        new("YourNumber", 74, 20, FieldType.Alphanumeric, Description: "Seu número (identificação da empresa)"),
        new("PaymentDate", 94, 8, FieldType.Date, Required: true, Description: "Data do pagamento"),
        new("Currency", 102, 3, FieldType.Alphanumeric, Required: true, Expected: "BRL", Description: "Tipo da moeda"),
        new("Amount", 120, 15, FieldType.Amount, Required: true, Description: "Valor do pagamento"),
    ]);

    public static readonly RecordSpec SegmentB = new("3B", "Detalhe segmento B", RecordKind.Detail,
    [
        Bank, Lot(), Type("3"),
        new("SequenceInLot", 9, 5, FieldType.Numeric, Required: true),
        new("Segment", 14, 1, FieldType.Alphanumeric, Required: true, Expected: "B"),
        new("BeneficiaryDocumentType", 18, 1, FieldType.Numeric, Required: true, Description: "1 = CPF, 2 = CNPJ"),
        new("BeneficiaryDocument", 19, 14, FieldType.Numeric, Required: true, Sensitive: true, Description: "CPF/CNPJ do favorecido"),
        new("Street", 33, 30, FieldType.Alphanumeric, Sensitive: true, Description: "Logradouro"),
    ]);

    public static readonly RecordSpec BatchTrailer = new("5", "Trailer de lote", RecordKind.BatchTrailer,
    [
        Bank, Lot(), Type("5"),
        new("RecordCount", 18, 6, FieldType.Numeric, Required: true, Description: "Quantidade de registros do lote (inclui header e trailer)"),
        new("TotalAmount", 24, 18, FieldType.Amount, Required: true, Description: "Somatória dos valores do lote"),
    ]);

    public static readonly RecordSpec FileTrailer = new("9", "Trailer de arquivo", RecordKind.FileTrailer,
    [
        Bank, Lot("9999"), Type("9"),
        new("LotCount", 18, 6, FieldType.Numeric, Required: true, Description: "Quantidade de lotes do arquivo"),
        new("RecordCount", 24, 6, FieldType.Numeric, Required: true, Description: "Quantidade de registros do arquivo"),
    ]);

    public override string Name => "CNAB 240 (FEBRABAN) — Pagamentos";
    public override int LineLength => 240;
    public override IReadOnlyList<RecordSpec> Records => [FileHeader, BatchHeader, SegmentA, SegmentB, BatchTrailer, FileTrailer];

    public override RecordSpec? Identify(string line)
    {
        if (line.Length < 8) return null;
        return line[7] switch
        {
            '0' => FileHeader,
            '1' => BatchHeader,
            '3' when line.Length >= 14 && line[13] == 'A' => SegmentA,
            '3' when line.Length >= 14 && line[13] == 'B' => SegmentB,
            '5' => BatchTrailer,
            '9' => FileTrailer,
            _ => null,
        };
    }

    public override string DescribeKey(string line) =>
        line.Length < 8 ? "?" : line[7] == '3' && line.Length >= 14 ? $"3{line[13]}" : line[7].ToString();

    public static readonly Cnab240Layout Instance = new();
}
