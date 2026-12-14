namespace ManikantPortFolio.Interfaces;

public interface IGeminiService
{
    Task<string> Generate(string question, string context, CancellationToken token);
}
