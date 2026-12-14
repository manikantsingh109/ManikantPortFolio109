namespace ManikantPortFolio.Interfaces;

public interface IContactService
{
    Task<IResult> Submit(Contact input);
}
