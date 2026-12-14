namespace ManikantPortFolio.Interfaces;

public interface IInteractionService
{
    Task<IResult> Ask(AskInput input, HttpContext ctx);
    Task<IResult> Track(ViewInput input);
}
