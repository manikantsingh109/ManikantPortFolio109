namespace ManikantPortFolio.Services;

public class ProfileService(IProfileRepository repository) : IProfileService
{
    public async Task<ProfileModel[]> ListAsync() =>
        Projection.Read<ProfileModel>(await repository.PublishedAsync());
}
