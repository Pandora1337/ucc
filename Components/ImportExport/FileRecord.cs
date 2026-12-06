namespace ucc.Components.ImportExport;

public sealed record FileRecord(string FileName, bool IsValid, string Message = "");