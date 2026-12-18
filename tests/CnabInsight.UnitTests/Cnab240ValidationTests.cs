using CnabInsight.Domain.Validation;

namespace CnabInsight.UnitTests;

public class Cnab240ValidationTests
{
    private readonly Application.ValidationService _validator = TestServices.Validator();

    private ValidationReport Validate(IEnumerable<string> lines) =>
        _validator.Validate(string.Join("\r\n", lines)).Report;

    [Fact]
    public void Valid_file_has_no_issues_and_correct_summary()
    {
        var report = _validator.Validate(new Cnab240Builder().WithBatch(10_000, 25_050).WithBatch(99).Build()).Report;

        report.Issues.Should().BeEmpty();
        report.IsValid.Should().BeTrue();
        report.Layout.Should().Contain("240");
        report.Summary.Batches.Should().Be(2);
        report.Summary.Details.Should().Be(6);
        report.Summary.TotalAmount.Should().Be(351.49m);
    }

    [Fact]
    public void Wrong_batch_total_is_reported_with_expected_value()
    {
        var lines = new Cnab240Builder().WithBatch(10_000, 5_000).BuildLines();
        lines[6] = Cnab240Builder.Set(lines[6], 24, 14_999L.ToString("000000000000000000"));

        var issue = Validate(lines).Issues.Should().ContainSingle().Subject;

        issue.Code.Should().Be("BATCH_TOTAL");
        issue.Line.Should().Be(7);
        issue.Expected.Should().Be("000000000000015000");
    }

    [Fact]
    public void Wrong_trailer_counters_are_reported()
    {
        var lines = new Cnab240Builder().WithBatch(100).BuildLines();
        lines[4] = Cnab240Builder.Set(lines[4], 18, "000003");               // batch trailer record count
        lines[5] = Cnab240Builder.Set(lines[5], 24, "000009");               // file trailer record count

        Validate(lines).Issues.Select(i => i.Code).Should().BeEquivalentTo("BATCH_COUNT", "FILE_RECORD_COUNT");
    }

    [Fact]
    public void Short_line_is_reported_once_and_not_parsed_further()
    {
        var lines = new Cnab240Builder().WithBatch(100).BuildLines();
        lines[2] = lines[2][..238];

        var issues = Validate(lines).Issues;

        issues.Should().Contain(i => i.Code == "LINE_LENGTH" && i.Line == 3 && i.Found == "238");
        issues.Should().NotContain(i => i.Code == "NOT_NUMERIC");
    }

    [Fact]
    public void Invalid_cnpj_check_digit_is_reported_without_echoing_the_document()
    {
        var lines = new Cnab240Builder().WithBatch(100).BuildLines();
        lines[0] = Cnab240Builder.Set(lines[0], 19, "11222333000199");

        var issue = Validate(lines).Issues.Should().ContainSingle().Subject;

        issue.Code.Should().Be("INVALID_DOCUMENT");
        issue.Found.Should().BeNull("personal data must never be echoed back");
    }

    [Fact]
    public void Non_numeric_amount_and_invalid_date_are_reported()
    {
        var lines = new Cnab240Builder().WithBatch(100).BuildLines();
        lines[2] = Cnab240Builder.Set(lines[2], 94, "31022026");
        lines[2] = Cnab240Builder.Set(lines[2], 120, "00000000000010,0");

        var codes = Validate(lines).Issues.Select(i => i.Code).ToList();

        codes.Should().Contain("INVALID_DATE").And.Contain("NOT_NUMERIC");
    }

    [Fact]
    public void Out_of_sequence_records_and_missing_batch_trailer_are_reported()
    {
        var lines = new Cnab240Builder().WithBatch(100, 200).BuildLines();
        lines[3] = Cnab240Builder.Set(lines[3], 9, "00007");
        lines.RemoveAt(6); // batch trailer

        var codes = Validate(lines).Issues.Select(i => i.Code).ToList();

        codes.Should().Contain("RECORD_SEQUENCE").And.Contain("UNCLOSED_BATCH");
    }

    [Fact]
    public void Record_from_another_bank_is_reported()
    {
        var lines = new Cnab240Builder().WithBatch(100).BuildLines();
        lines[2] = Cnab240Builder.Set(lines[2], 1, "237");

        Validate(lines).Issues.Should().Contain(i => i.Code == "BANK_MISMATCH" && i.Line == 3 && i.Expected == "341");
    }
}
