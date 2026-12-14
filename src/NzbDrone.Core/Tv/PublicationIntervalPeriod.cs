using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Tv
{
    /// <summary>
    /// A publication interval that applies over a date range. Wikidata can hold
    /// several P2896 statements with P580 (start) / P582 (end) qualifiers, so a
    /// publication can change its cadence over time.
    /// </summary>
    public class PublicationIntervalPeriod : IEmbeddedDocument
    {
        public PublicationIntervalType Interval { get; set; }
        public DateTime? Start { get; set; }
        public DateTime? End { get; set; }
    }
}
