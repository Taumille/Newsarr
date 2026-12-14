using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Parser.Model
{
    public enum ReleaseType
    {
        Unknown = 0,

        [FieldOption(label: "Single Issue")]
        SingleEpisode = 1,

        [FieldOption(label: "Multi-Issue")]
        MultiEpisode = 2,

        [FieldOption(label: "Year Pack")]
        SeasonPack = 3
    }
}
