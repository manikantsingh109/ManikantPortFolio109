namespace ManikantPortFolio.Interfaces;

public interface IPublicApiService
{
    Task<IResult> Profile();
    Task<IResult> List(string? category, int? page, int? pageSize);
    Task<IResult> Detail(string slug);
    Task<IResult> Sitemap();
    IResult Robots();
}
