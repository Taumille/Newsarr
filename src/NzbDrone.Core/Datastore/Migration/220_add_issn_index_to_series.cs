using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(220)]
    public class add_issn_index_to_series : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // ISSN is the canonical lookup identity for publications. Kept
            // non-unique: uniqueness is enforced in the app layer (the add flow
            // dedupes by ISSN/QID), and a hard constraint would break existing
            // data and tests. NULLs (TV series) are unaffected.
            Create.Index().OnTable("Series").OnColumn("Issn");
        }
    }
}
