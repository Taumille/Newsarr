using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class NewspaperFixture : IntegrationTest
    {
        [Test]
        [Order(0)]
        public void add_newspaper_with_tags_should_store_them()
        {
            EnsureNoNewspaper(266189, "The Blacklist");
            var tag = EnsureTag("abc");

            var newspaper = Newspaper.Lookup("tvdb:266189").Single();

            newspaper.QualityProfileId = 1;
            newspaper.Path = Path.Combine(NewspaperRootFolder, newspaper.Title);
            newspaper.Tags = new HashSet<int>();
            newspaper.Tags.Add(tag.Id);

            var result = Newspaper.Post(newspaper);

            result.Should().NotBeNull();
            result.Tags.Should().Equal(tag.Id);
        }

        [Test]
        [Order(0)]
        public void add_newspaper_without_profileid_should_return_badrequest()
        {
            EnsureNoNewspaper(266189, "The Blacklist");

            var newspaper = Newspaper.Lookup("tvdb:266189").Single();

            newspaper.Path = Path.Combine(NewspaperRootFolder, newspaper.Title);

            Newspaper.InvalidPost(newspaper);
        }

        [Test]
        [Order(0)]
        public void add_newspaper_without_path_should_return_badrequest()
        {
            EnsureNoNewspaper(266189, "The Blacklist");

            var newspaper = Newspaper.Lookup("tvdb:266189").Single();

            newspaper.QualityProfileId = 1;

            Newspaper.InvalidPost(newspaper);
        }

        [Test]
        [Order(1)]
        public void add_newspaper()
        {
            EnsureNoNewspaper(266189, "The Blacklist");

            var newspaper = Newspaper.Lookup("tvdb:266189").Single();

            newspaper.QualityProfileId = 1;
            newspaper.Path = Path.Combine(NewspaperRootFolder, newspaper.Title);

            var result = Newspaper.Post(newspaper);

            result.Should().NotBeNull();
            result.Id.Should().NotBe(0);
            result.QualityProfileId.Should().Be(1);
            result.Path.Should().Be(Path.Combine(NewspaperRootFolder, newspaper.Title));
        }

        [Test]
        [Order(2)]
        public void get_all_newspaper()
        {
            EnsureNewspaper(266189, "The Blacklist");
            EnsureNewspaper(73065, "Archer");

            Newspaper.All().Should().NotBeNullOrEmpty();
            Newspaper.All().Should().Contain(v => v.TvdbId == 73065);
            Newspaper.All().Should().Contain(v => v.TvdbId == 266189);
        }

        [Test]
        [Order(2)]
        public void get_newspaper_by_id()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist");

            var result = Newspaper.Get(newspaper.Id);

            result.TvdbId.Should().Be(266189);
        }

        [Test]
        public void get_newspaper_by_unknown_id_should_return_404()
        {
            var result = Newspaper.InvalidGet(1000000);
        }

        [Test]
        [Order(2)]
        public void update_newspaper_profile_id()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist");

            var profileId = 1;
            if (newspaper.QualityProfileId == profileId)
            {
                profileId = 2;
            }

            newspaper.QualityProfileId = profileId;

            var result = Newspaper.Put(newspaper);

            Newspaper.Get(newspaper.Id).QualityProfileId.Should().Be(profileId);
        }

        [Test]
        [Order(3)]
        public void update_newspaper_monitored()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist", false);

            newspaper.Monitored.Should().BeFalse();
            newspaper.Seasons.First().Monitored.Should().BeFalse();

            newspaper.Monitored = true;
            newspaper.Seasons.ForEach(season =>
            {
                season.Monitored = true;
            });

            var result = Newspaper.Put(newspaper);

            result.Monitored.Should().BeTrue();
            result.Seasons.First().Monitored.Should().BeTrue();
        }

        [Test]
        [Order(3)]
        public void update_newspaper_tags()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist");
            var tag = EnsureTag("abc");

            if (newspaper.Tags.Contains(tag.Id))
            {
                newspaper.Tags.Remove(tag.Id);

                var result = Newspaper.Put(newspaper);
                Newspaper.Get(newspaper.Id).Tags.Should().NotContain(tag.Id);
            }
            else
            {
                newspaper.Tags.Add(tag.Id);

                var result = Newspaper.Put(newspaper);
                Newspaper.Get(newspaper.Id).Tags.Should().Contain(tag.Id);
            }
        }

        [Test]
        [Order(4)]
        public void delete_newspaper()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist");

            Newspaper.Get(newspaper.Id).Should().NotBeNull();

            Newspaper.Delete(newspaper.Id);

            Newspaper.All().Should().NotContain(v => v.TvdbId == 266189);
        }

        [Test]
        public void update_newspaper_without_movefiles_should_update_path_immediately()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist");

            var newPath = GetTempDirectory("NewNewspaperPath");
            newspaper.Path = newPath;

            Newspaper.Put(newspaper, moveFiles: false);

            var result = Newspaper.Get(newspaper.Id);

            result.Path.Should().Be(newPath);
            result.PendingPath.Should().BeNullOrEmpty();
        }

        [Test]
        public void update_newspaper_with_movefiles_should_broadcast_persisted_state_not_requested_path()
        {
            var newspaper = EnsureNewspaper(266189, "The Blacklist");

            var oldPath = newspaper.Path;
            var destinationPath = GetTempDirectory("Moved");

            newspaper.Path = destinationPath;

            ConnectSignalR().Wait();

            Newspaper.Put(newspaper, moveFiles: true);

            WaitForCompletion(() => SignalRMessages.Any(m =>
                m.Name == "newspaper" &&
                m.Body is JsonElement body &&
                body.TryGetProperty("resource", out var resource) &&
                resource.TryGetProperty("path", out var resourcePath) &&
                resourcePath.GetString() == oldPath &&
                resource.TryGetProperty("pendingPath", out var resourcePendingPath) &&
                resourcePendingPath.GetString() == destinationPath));

            Commands.WaitAll();
        }
    }
}
