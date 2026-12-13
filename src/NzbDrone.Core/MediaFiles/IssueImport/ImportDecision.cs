using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.IssueImport
{
    public class ImportDecision
    {
        public LocalIssue LocalIssue { get; private set; }
        public IEnumerable<ImportRejection> Rejections { get; private set; }

        public bool Approved => Rejections.Empty();

        public ImportDecision(LocalIssue localIssue, params ImportRejection[] rejections)
        {
            LocalIssue = localIssue;
            Rejections = rejections.ToList();
        }
    }
}
