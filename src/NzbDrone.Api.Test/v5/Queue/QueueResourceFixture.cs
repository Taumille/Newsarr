using System.Collections.Generic;
using FluentAssertions;
using Newsarr.Api.V5.Queue;
using NUnit.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Api.Test.v5.Queue
{
    [TestFixture]
    public class QueueResourceFixture
    {
        [Test]
        public void should_group_issues_by_season()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Issues =
                [
                    new Issue { Id = 1, SeasonNumber = 1, IssueFileId = 1 },
                    new Issue { Id = 2, SeasonNumber = 1 },
                    new Issue { Id = 3, SeasonNumber = 2 }
                ]
            };

            var resource = queue.ToResource(false, false);

            resource.Seasons.Should().BeEquivalentTo(new List<QueueSeasonResource>
            {
                new() { SeasonNumber = 1, IssueCount = 2, IssuesWithFilesCount = 1 },
                new() { SeasonNumber = 2, IssueCount = 1, IssuesWithFilesCount = 0 }
            });
        }

        [Test]
        public void should_return_empty_seasons_when_queue_item_has_no_issues()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Issues = []
            };

            var resource = queue.ToResource(false, false);

            resource.Seasons.Should().BeEmpty();
        }
    }
}
