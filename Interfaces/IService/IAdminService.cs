namespace ManikantPortFolio.Interfaces;

public interface IAdminService
{
    Task<WorkspaceModel?> Workspace(
        string section,
        int page,
        string? status,
        int days,
        int size = 20
    );
    Task<IResult> Read(string resource, Guid? id, int page, int size, string? status, int days);
    Task<IResult> Write(string resource, Guid? id, JsonObject draft, bool create);
    Task<IResult> Revise(Guid id, string action);
    Task<IResult> Message(Guid id, string? status, bool delete);
}
