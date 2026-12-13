using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedExtraFilesFixture : DbTest<CleanupOrphanedExtraFiles, OtherExtraFile>
    {
        [Test]
        public void should_delete_extra_files_that_dont_have_a_coresponding_newspaper()
        {
            var issueFile = Builder<IssueFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(issueFile);

            var extraFile = Builder<OtherExtraFile>.CreateNew()
                                                    .With(m => m.IssueFileId = issueFile.Id)
                                                    .BuildNew();

            Db.Insert(extraFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_extra_files_that_have_a_coresponding_newspaper()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .BuildNew();

            var issueFile = Builder<IssueFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(newspaper);
            Db.Insert(issueFile);

            var extraFile = Builder<OtherExtraFile>.CreateNew()
                                                    .With(m => m.NewspaperId = newspaper.Id)
                                                    .With(m => m.IssueFileId = issueFile.Id)
                                                    .BuildNew();

            Db.Insert(extraFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }

        [Test]
        public void should_delete_extra_files_that_dont_have_a_coresponding_issue_file()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .BuildNew();

            Db.Insert(newspaper);

            var extraFile = Builder<OtherExtraFile>.CreateNew()
                                                    .With(m => m.NewspaperId = newspaper.Id)
                                                    .With(m => m.IssueFileId = 10)
                                                    .BuildNew();

            Db.Insert(extraFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_extra_files_that_have_a_coresponding_issue_file()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .BuildNew();

            var issueFile = Builder<IssueFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(newspaper);
            Db.Insert(issueFile);

            var extraFile = Builder<OtherExtraFile>.CreateNew()
                                                    .With(m => m.NewspaperId = newspaper.Id)
                                                    .With(m => m.IssueFileId = issueFile.Id)
                                                    .BuildNew();

            Db.Insert(extraFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }

        [Test]
        public void should_delete_extra_files_that_have_issuefileid_of_zero()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .BuildNew();

            Db.Insert(newspaper);

            var extraFile = Builder<OtherExtraFile>.CreateNew()
                                                 .With(m => m.NewspaperId = newspaper.Id)
                                                 .With(m => m.IssueFileId = 0)
                                                 .BuildNew();

            Db.Insert(extraFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(0);
        }
    }
}
