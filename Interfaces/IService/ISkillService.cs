namespace ManikantPortFolio.Interfaces;

public interface ISkillService
{
    Task<SkillModel[]> ListAsync();
}
