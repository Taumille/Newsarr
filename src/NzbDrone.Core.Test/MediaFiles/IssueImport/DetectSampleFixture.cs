using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport
{
    [TestFixture]
    public class DetectSampleFixture : CoreTest<DetectSample>
    {
        private Newspaper _newspaper;
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.NewspaperType = NewspaperTypes.Standard)
                                     .With(s => s.Runtime = 30)
                                     .Build();

            var issues = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.SeasonNumber = 1)
                                           .Build()
                                           .ToList();

            _localIssue = new LocalIssue
                                {
                                    Path = @"C:\Test\30 Rock\30.rock.s01e01.avi",
                                    Issues = issues,
                                    Newspaper = _newspaper,
                                    Quality = new QualityModel(Quality.HDTV720p),
                                };
        }

        private void GivenRuntime(int seconds)
        {
            var runtime = new TimeSpan(0, 0, seconds);

            Mocker.GetMock<IVideoFileInfoReader>()
                  .Setup(s => s.GetRunTime(It.IsAny<string>()))
                  .Returns(runtime);

            _localIssue.MediaInfo = Builder<MediaInfoModel>.CreateNew().With(m => m.RunTime = runtime).Build();
        }

        [Test]
        public void should_return_false_if_season_zero()
        {
            _localIssue.Issues[0].SeasonNumber = 0;

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_for_flv()
        {
            _localIssue.Path = @"C:\Test\some.show.s01e01.flv";

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(c => c.GetRunTime(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_return_false_for_strm()
        {
            _localIssue.Path = @"C:\Test\some.show.s01e01.strm";

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(c => c.GetRunTime(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_runtime()
        {
            GivenRuntime(120);

            Subject.IsSample(_localIssue.Newspaper,
                             _localIssue.Path,
                             _localIssue.IsSpecial);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(v => v.GetRunTime(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_return_true_if_runtime_is_less_than_minimum()
        {
            GivenRuntime(60);

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_return_false_if_runtime_greater_than_minimum()
        {
            GivenRuntime(600);

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_if_runtime_greater_than_webisode_minimum()
        {
            _newspaper.Runtime = 6;
            GivenRuntime(299);

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_if_runtime_greater_than_anime_short_minimum()
        {
            _newspaper.Runtime = 2;
            GivenRuntime(60);

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_true_if_runtime_less_than_anime_short_minimum()
        {
            _newspaper.Runtime = 2;
            GivenRuntime(10);

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_return_indeterminate_if_mediainfo_result_is_null()
        {
            Mocker.GetMock<IVideoFileInfoReader>()
                  .Setup(s => s.GetRunTime(It.IsAny<string>()))
                  .Returns((TimeSpan?)null);

            Subject.IsSample(_localIssue.Newspaper,
                             _localIssue.Path,
                             _localIssue.IsSpecial).Should().Be(DetectSampleResult.Indeterminate);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_treat_daily_issue_a_special()
        {
            GivenRuntime(600);
            _newspaper.NewspaperType = NewspaperTypes.Daily;
            _localIssue.Issues[0].SeasonNumber = 0;

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_for_anime_special()
        {
            _newspaper.NewspaperType = NewspaperTypes.Anime;
            _localIssue.Issues[0].SeasonNumber = 0;

            Subject.IsSample(_localIssue.Newspaper,
                _localIssue.Path,
                _localIssue.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_use_runtime_from_media_info()
        {
            GivenRuntime(120);

            _localIssue.Newspaper.Runtime = 30;
            _localIssue.Issues.First().Runtime = 30;

            Subject.IsSample(_localIssue).Should().Be(DetectSampleResult.Sample);

            Mocker.GetMock<IVideoFileInfoReader>().Verify(v => v.GetRunTime(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_runtime_from_issue_over_newspaper()
        {
            GivenRuntime(120);

            _localIssue.Newspaper.Runtime = 5;
            _localIssue.Issues.First().Runtime = 30;

            Subject.IsSample(_localIssue).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_default_to_45_minutes_if_runtime_is_zero()
        {
            GivenRuntime(120);

            _localIssue.Newspaper.Runtime = 0;
            _localIssue.Issues.First().Runtime = 0;

            Subject.IsSample(_localIssue).Should().Be(DetectSampleResult.Sample);
        }
    }
}
