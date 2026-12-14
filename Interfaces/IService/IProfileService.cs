namespace ManikantPortFolio.Interfaces;

public interface IProfileService
{
    Task<ProfileModel[]> ListAsync();
}
