namespace CnabInsight.UnitTests;

public class Cnab400ValidationTests
{
    private readonly Application.ValidationService _validator = TestServices.Validator();

    [Fact]
    public void Valid_file_is_detected_as_cnab400_without_issues()
    {
        var report = _validator.Validate(string.Join("\n", Cnab400Builder.BuildLines(3))).Report;

        report.Layout.Should().Contain("400");
        report.Issues.Should().BeEmpty();
        report.Summary.Details.Should().Be(3);
        report.Summary.TotalAmount.Should().Be(450.03m);
    }

    [Fact]
    public void Broken_sequence_and_due_date_before_issue_are_reported()
    {
        var lines = Cnab400Builder.BuildLines(2);
        lines[1] = Cnab240Builder.Set(lines[1], 395, "000005");
        lines[2] = Cnab240Builder.Set(lines[2], 121, DateTime.UtcNow.AddDays(-10).ToString("ddMMyy"));

        var codes = _validator.Validate(string.Join("\n", lines)).Report.Issues.Select(i => i.Code);

        codes.Should().BeEquivalentTo("RECORD_SEQUENCE", "DUE_BEFORE_ISSUE");
    }
}
