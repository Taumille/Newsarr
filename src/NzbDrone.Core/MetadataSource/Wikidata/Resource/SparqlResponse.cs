using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.Wikidata.Resource
{
    public class SparqlResponse
    {
        public SparqlResults Results { get; set; }
    }

    public class SparqlResults
    {
        public List<Dictionary<string, SparqlValue>> Bindings { get; set; }
    }

    public class SparqlValue
    {
        public string Type { get; set; }
        public string Value { get; set; }

        [JsonProperty("xml:lang")]
        public string Language { get; set; }

        public string Datatype { get; set; }
    }
}
