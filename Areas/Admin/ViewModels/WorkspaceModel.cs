namespace ManikantPortFolio.Areas.Admin.ViewModels;

public record EditorItem(
    Guid Id,
    string Kind,
    string Version,
    JsonObject Draft,
    bool Published
);

public record Dashboard(int Projects, int Unread, int Messages);

public record AssetItem(Guid Id, string Mime, string Alt, bool Approved, long Bytes);

public record InboxItem(
    Guid Id,
    string Name,
    string Email,
    string Subject,
    string Body,
    string Status,
    DateTimeOffset CreatedUtc
);

public record Page<T>(T[] Items, int Total, int Number, int Size);

public record WorkspaceModel(
    string Section,
    Dashboard? Stats = null,
    EditorItem[]? Entries = null,
    InboxItem[]? Messages = null,
    AssetItem[]? Assets = null,
    int Page = 1,
    int Total = 0,
    string? Status = null
);

public record State(string Status);

public record PasswordChange(string CurrentPassword, string NewPassword);
