namespace ManikantPortFolio.Interfaces;

public interface IProjectService
{
    Task<ProjectModel[]> ListAsync();
    Task<DetailModel?> DetailAsync(string slug);
}
