namespace ManikantPortFolio.Interfaces;

public interface IFileService
{
    Task<IResult> Upload(HttpContext ctx);
    Task<IResult> Approve(Guid id, HttpContext ctx);
    Task<IResult> Serve(Guid? id);
}
