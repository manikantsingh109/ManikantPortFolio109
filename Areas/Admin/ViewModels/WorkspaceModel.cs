namespace ManikantPortFolio.Areas.Admin.ViewModels;

public record HistoryItem(Guid Id, string Status, DateTimeOffset CreatedUtc);

public record EditorItem(
    Guid Id,
    string Kind,
    Guid Latest,
    string Version,
    JsonObject Draft,
    bool Published,
    HistoryItem[] History
);

public record Dashboard(int Projects, int Unread, int Views);

public record AssetItem(Guid Id, string Mime, string Alt, bool Approved, long Bytes);

public record NotificationItem(string State, string? LastErrorCode);

public record InboxItem(
    Guid Id,
    string Name,
    string Email,
    string Subject,
    string Body,
    string Status,
    DateTimeOffset CreatedUtc,
    NotificationItem Notification
);

public record ViewCount(DateOnly Day, string Route, int Count);

public record Analytics(int Contacts, ViewCount[] PageViews);

public record Page<T>(T[] Items, int Total, int Number, int Size);

public record WorkspaceModel(
    string Section,
    Dashboard? Stats = null,
    EditorItem[]? Entries = null,
    InboxItem[]? Messages = null,
    AssetItem[]? Assets = null,
    Analytics? Report = null,
    int Page = 1,
    int Total = 0,
    string? Status = null,
    int Days = 30
);

public record State(string Status);

public record PasswordChange(string CurrentPassword, string NewPassword);
