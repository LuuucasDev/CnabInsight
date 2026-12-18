using CnabInsight.Application.Parsing;

namespace CnabInsight.UnitTests;

public class ParserTests
{
    [Fact]
    public void Unknown_line_length_is_rejected_with_a_clear_message()
    {
        var act = () => CnabParser.Parse("abc\r\ndef");

        act.Should().Throw<UnsupportedLayoutException>().WithMessage("*240*400*");
    }

    [Fact]
    public void Empty_file_is_rejected()
    {
        var act = () => CnabParser.Parse("\r\n\r\n");

        act.Should().Throw<UnsupportedLayoutException>();
    }

    [Fact]
    public void Trailing_eof_marker_and_blank_lines_are_ignored()
    {
        var content = new Cnab240Builder().WithBatch(1).Build() + "\u001a\r\n\r\n";

        CnabParser.Parse(content).Lines.Should().HaveCount(6);
    }
}
