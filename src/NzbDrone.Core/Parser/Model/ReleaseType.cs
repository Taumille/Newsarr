using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Parser.Model
{
    public enum ReleaseType
    {
        Unknown = 0,

        [FieldOption(label: "Single Issue")]
        SingleIssue = 1,

        [FieldOption(label: "Multi-Issue")]
        MultiIssue = 2,

        [FieldOption(label: "Season Pack")]
        SeasonPack = 3,

        [FieldOption(label: "Multi-Season Pack")]
        MultiSeasonPack = 4
    }
}
