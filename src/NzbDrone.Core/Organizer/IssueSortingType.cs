namespace NzbDrone.Core.Organizer
{
    public class IssueSortingType
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Pattern { get; set; }
        public string IssueSeparator { get; set; }
    }
}
