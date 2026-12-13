using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class AddNewspaperFixture : CoreTest<AddNewspaperService>
    {
        private Newspaper _fakeNewspaper;

        [SetUp]
        public void Setup()
        {
            _fakeNewspaper = Builder<Newspaper>
                .CreateNew()
                .With(s => s.Path = null)
                .Build();
        }

        private void GivenValidNewspaper(int tvdbId)
        {
            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(tvdbId, Language.English, It.IsAny<string>()))
                  .Returns(new Tuple<Newspaper, List<Issue>>(_fakeNewspaper, new List<Issue>()));
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetNewspaperFolder(It.IsAny<Newspaper>(), null))
                  .Returns<Newspaper, NamingConfig>((c, n) => c.Title);

            Mocker.GetMock<IAddNewspaperValidator>()
                  .Setup(s => s.Validate(It.IsAny<Newspaper>()))
                  .Returns(new ValidationResult());
        }

        [Test]
        public void should_be_able_to_add_a_newspaper_without_passing_in_title()
        {
            var newNewspaper = new Newspaper
            {
                TvdbId = 1,
                RootFolderPath = @"C:\Test\TV",
                Language = Language.English
            };

            GivenValidNewspaper(newNewspaper.TvdbId);
            GivenValidPath();

            var newspaper = Subject.AddNewspaper(newNewspaper);

            newspaper.Title.Should().Be(_fakeNewspaper.Title);
        }

        [Test]
        public void should_have_proper_path()
        {
            var newNewspaper = new Newspaper
                            {
                                TvdbId = 1,
                                RootFolderPath = @"C:\Test\TV",
                                Language = Language.English
                            };

            GivenValidNewspaper(newNewspaper.TvdbId);
            GivenValidPath();

            var newspaper = Subject.AddNewspaper(newNewspaper);

            newspaper.Path.Should().Be(Path.Combine(newNewspaper.RootFolderPath, _fakeNewspaper.Title));
        }

        [Test]
        public void should_throw_if_newspaper_validation_fails()
        {
            var newNewspaper = new Newspaper
            {
                TvdbId = 1,
                Path = @"C:\Test\TV\Title1",
                Language = Language.English
            };

            GivenValidNewspaper(newNewspaper.TvdbId);

            Mocker.GetMock<IAddNewspaperValidator>()
                  .Setup(s => s.Validate(It.IsAny<Newspaper>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddNewspaper(newNewspaper));
        }

        [Test]
        public void should_throw_if_newspaper_cannot_be_found()
        {
            var newNewspaper = new Newspaper
            {
                TvdbId = 1,
                Path = @"C:\Test\TV\Title1",
                Language = Language.English
            };

            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(newNewspaper.TvdbId, Language.English, It.IsAny<string>()))
                  .Throws(new NewspaperNotFoundException(newNewspaper.TvdbId));

            Mocker.GetMock<IAddNewspaperValidator>()
                  .Setup(s => s.Validate(It.IsAny<Newspaper>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddNewspaper(newNewspaper));

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_fetch_newspaper_info_using_the_language_on_the_newspaper()
        {
            var newNewspaper = new Newspaper
            {
                TvdbId = 1,
                RootFolderPath = @"C:\Test\TV",
                Language = Language.Spanish
            };

            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Setup(s => s.GetNewspaperInfo(newNewspaper.TvdbId, Language.Spanish, It.IsAny<string>()))
                  .Returns(new Tuple<Newspaper, List<Issue>>(_fakeNewspaper, new List<Issue>()));

            GivenValidPath();

            var newspaper = Subject.AddNewspaper(newNewspaper);

            newspaper.Language.Should().Be(Language.Spanish);

            Mocker.GetMock<IProvideNewspaperInfo>()
                  .Verify(s => s.GetNewspaperInfo(newNewspaper.TvdbId, Language.Spanish, It.IsAny<string>()), Times.Once());
        }
    }
}
