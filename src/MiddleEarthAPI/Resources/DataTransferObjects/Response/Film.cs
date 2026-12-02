#nullable enable

using System.Collections.Immutable;

namespace MiddleEarthAPI.Resources.DataTransferObjects.Response
{
    public sealed record Film(
        int FilmId,
        string Name,
        int ReleaseYear,
        string Director,
        int SourceBookId,
        string SourceUrl,
        ImmutableArray<int>? AdditionalSourceBookIds = null,
        string? SourceSection = null);
}
