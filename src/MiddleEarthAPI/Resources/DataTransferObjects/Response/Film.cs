#nullable enable

namespace MiddleEarthAPI.Resources.DataTransferObjects.Response
{
    public sealed record Film(
        int FilmId,
        string Name,
        int ReleaseYear,
        string Director,
        int SourceBookId,
        string SourceUrl);
}
