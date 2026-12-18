using CnabInsight.Application.Parsing;
using CnabInsight.Domain.Validation;

namespace CnabInsight.Application.Rules;

/// <summary>Validates CPF/CNPJ check digits wherever a document-type/document pair exists.</summary>
public sealed class DocumentRule : IValidationRule
{
    private static readonly (string Type, string Document)[] Pairs =
    [
        ("CompanyDocumentType", "CompanyDocument"),
        ("BeneficiaryDocumentType", "BeneficiaryDocument"),
        ("PayerDocumentType", "PayerDocument"),
    ];

    public bool AppliesTo(ParsedFile file) => true;

    public IEnumerable<ValidationIssue> Validate(ParsedFile file)
    {
        foreach (var line in file.Lines.Where(l => l.Record is not null && l.Raw.Length == file.Layout.LineLength))
        {
            foreach (var (typeName, docName) in Pairs)
            {
                var docField = line.Record!.Field(docName);
                if (docField is null || line.Record.Field(typeName) is null) continue;

                var type = line[typeName].Trim();
                var doc = line[docName];
                if (!FieldValues.IsNumeric(type) || !FieldValues.IsNumeric(doc)) continue; // reported by FieldFormatRule

                if (type.TrimStart('0') is not ("1" or "2"))
                {
                    yield return new ValidationIssue("INVALID_DOCUMENT_TYPE", Severity.Error, line.Number,
                        $"Tipo de inscrição \"{type}\" inválido; use 1 (CPF) ou 2 (CNPJ).", typeName, Found: type);
                }
                else if (!DocumentValidator.IsValid(type, doc))
                {
                    var kind = type.TrimStart('0') == "1" ? "CPF" : "CNPJ";
                    yield return new ValidationIssue("INVALID_DOCUMENT", Severity.Error, line.Number,
                        $"O {kind} informado em {docName} tem dígito verificador inválido.", docName, docField.Start, docField.Length);
                }
            }
        }
    }
}
