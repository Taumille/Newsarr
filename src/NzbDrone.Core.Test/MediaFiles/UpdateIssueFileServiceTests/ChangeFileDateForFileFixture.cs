using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.UpdateIssueFileServiceTests
{
    [TestFixture]
    public class ChangeFileDateForFileFixture : CoreTest<UpdateIssueFileService>
    {
        private readonly DateTime _veryOldAirDateUtc = new(1965, 01, 01, 0, 0, 0, 512, 512, DateTimeKind.Utc);
        private DateTime _lastWrite = new(2025, 07, 27, 12, 0, 0, 512, 512, DateTimeKind.Utc);
        private Newspaper _newspaper;
        private IssueFile _issueFile;
        private string _newspaperFolder;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _newspaperFolder = @"C:\Test\TV\Newspaper Title".AsOsAgnostic();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = _newspaperFolder)
                                     .Build();

            _issues = Builder<Issue>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.AirDateUtc = _lastWrite.AddDays(2))
                                        .Build()
                                        .ToList();

            _issueFile = Builder<IssueFile>.CreateNew()
                                               .With(f => f.Path = Path.Combine(_newspaper.Path, "Season 1", "Newspaper Title - S01E01.mkv").AsOsAgnostic())
                                               .With(f => f.RelativePath = @"Season 1\Newspaper Title - S01E01.mkv".AsOsAgnostic())
                                               .Build();

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileGetLastWrite(_issueFile.Path))
                .Returns(() => _lastWrite);

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileSetLastWriteTime(_issueFile.Path, It.IsAny<DateTime>()))
                .Callback<string, DateTime>((path, dateTime) =>
                {
                    _lastWrite = dateTime.Kind == DateTimeKind.Utc
                        ? dateTime
                        : dateTime.ToUniversalTime();
                });

            Mocker.GetMock<IConfigService>()
                .Setup(x => x.FileDate)
                .Returns(FileDateType.LocalAirDate);
        }

        [Test]
        public void should_change_date_once_only()
        {
            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);

            Subject.ChangeFileDateForFile(_issueFile, _newspaper, _issues);
            Subject.ChangeFileDateForFile(_issueFile, _newspaper, _issues);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_issueFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_issueFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_issues[0].AirDateUtc.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_clamp_mtime_on_posix()
        {
            PosixOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _issues[0].AirDateUtc = _veryOldAirDateUtc;

            Subject.ChangeFileDateForFile(_issueFile, _newspaper, _issues);
            Subject.ChangeFileDateForFile(_issueFile, _newspaper, _issues);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_issueFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_issueFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(DateTimeExtensions.EpochTime.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_not_clamp_mtime_on_windows()
        {
            WindowsOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _issues[0].AirDateUtc = _veryOldAirDateUtc;

            Subject.ChangeFileDateForFile(_issueFile, _newspaper, _issues);
            Subject.ChangeFileDateForFile(_issueFile, _newspaper, _issues);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_issueFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_issueFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_issues[0].AirDateUtc.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }
    }
}
