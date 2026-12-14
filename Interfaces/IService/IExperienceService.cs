namespace ManikantPortFolio.Interfaces;

public interface IExperienceService
{
    Task<ExperienceModel[]> ListAsync();
}
