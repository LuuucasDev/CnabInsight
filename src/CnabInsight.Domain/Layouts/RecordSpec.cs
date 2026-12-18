namespace CnabInsight.Domain.Layouts;

public enum RecordKind
{
    FileHeader,
    BatchHeader,
    Detail,
    BatchTrailer,
    FileTrailer,
}

public sealed record RecordSpec(string Code, string Name, RecordKind Kind, IReadOnlyList<FieldSpec> Fields)
{
    public FieldSpec? Field(string name) => Fields.FirstOrDefault(f => f.Name == name);
}
