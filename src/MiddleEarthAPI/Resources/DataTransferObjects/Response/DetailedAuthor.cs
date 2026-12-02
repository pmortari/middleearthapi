namespace MiddleEarthAPI.Resources.DataTransferObjects.Response
{
    public record DetailedAuthor
    {
        public int AuthorId { get; set; }
        public string Name { get; set; }
        public System.DateOnly? BirthDate { get; set; }
        public System.DateOnly? DeathDate { get; set; }
        public string Biography { get; set; }
        public string SourceUrl { get; set; }
    }
}
