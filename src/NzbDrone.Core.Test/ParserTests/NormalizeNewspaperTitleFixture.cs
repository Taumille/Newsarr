using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class NormalizeNewspaperTitleFixture : CoreTest
    {
        [TestCase("Newspaper", "newspaper")]
        [TestCase("Newspaper (2009)", "newspaper2009")]
        [TestCase("Newspaper.2010", "newspaper2010")]
        [TestCase("Newspaper_and_Title_Newsarr", "newspapertitlenewsarr")]
        public void should_normalize_newspaper_title(string parsedNewspaperName, string newspaperName)
        {
            var result = parsedNewspaperName.CleanNewspaperTitle();
            result.Should().Be(newspaperName);
        }

        [TestCase("CaPitAl", "capital")]
        [TestCase("peri.od", "period")]
        [TestCase("this.^&%^**$%@#$!That", "thisthat")]
        [TestCase("test/test", "testtest")]
        [TestCase("90210", "90210")]
        [TestCase("24", "24")]
        [TestCase("Test: Something à Deux", "testsomethingdeux")]
        [TestCase("Parler à", "parlera")]
        [TestCase("Ríkið", "rikid")]
        public void should_remove_special_characters_and_casing(string dirty, string clean)
        {
            var result = dirty.CleanNewspaperTitle();
            result.Should().Be(clean);
        }

        [TestCase("the")]
        [TestCase("and")]
        [TestCase("or")]
        [TestCase("an")]
        [TestCase("of")]
        public void should_remove_common_words_from_middle_of_title(string word)
        {
            var dirtyFormat = new[]
                            {
                                "word.{0}.word",
                                "word {0} word",
                                "word-{0}-word"
                            };

            foreach (var s in dirtyFormat)
            {
                var dirty = string.Format(s, word);
                dirty.CleanNewspaperTitle().Should().Be("wordword");
            }
        }

        [TestCase("the")]
        [TestCase("and")]
        [TestCase("or")]
        [TestCase("an")]
        [TestCase("of")]
        public void should_not_remove_common_words_from_end_of_title(string word)
        {
            var dirtyFormat = new[]
                              {
                                  "word.word.{0}",
                                  "word-word-{0}",
                                  "word-word {0}"
                              };

            foreach (var s in dirtyFormat)
            {
                var dirty = string.Format(s, word);
                dirty.CleanNewspaperTitle().Should().Be("wordword" + word.ToLower());
            }
        }

        [Test]
        public void should_remove_a_from_middle_of_title()
        {
            var dirtyFormat = new[]
                            {
                                "word.{0}.word",
                                "word {0} word",
                                "word-{0}-word",
                            };

            foreach (var s in dirtyFormat)
            {
                var dirty = string.Format(s, "a");
                dirty.CleanNewspaperTitle().Should().Be("wordword");
            }
        }

        [TestCase("the")]
        [TestCase("and")]
        [TestCase("or")]
        [TestCase("a")]
        [TestCase("an")]
        [TestCase("of")]
        public void should_not_remove_common_words_in_the_middle_of_word(string word)
        {
            var dirtyFormat = new[]
                            {
                                "word.{0}word",
                                "word {0}word",
                                "word-{0}word",
                                "word{0}.word",
                                "word{0}-word",
                                "word{0}-word",
                            };

            foreach (var s in dirtyFormat)
            {
                var dirty = string.Format(s, word);
                dirty.CleanNewspaperTitle().Should().Be("word" + word.ToLower() + "word");
            }
        }

        [TestCase("The Newspaper", "thenewspaper")]
        [TestCase("The Newspaper Show With Newsarr Dev", "thenewspapershowwithnewsarrdev")]
        [TestCase("The.Newspaper.Show", "thenewspapershow")]
        public void should_not_remove_from_the_beginning_of_the_title(string parsedNewspaperName, string newspaperName)
        {
            var result = parsedNewspaperName.CleanNewspaperTitle();
            result.Should().Be(newspaperName);
        }

        [TestCase("the")]
        [TestCase("and")]
        [TestCase("or")]
        [TestCase("a")]
        [TestCase("an")]
        [TestCase("of")]
        public void should_not_clean_word_from_beginning_of_string(string word)
        {
            var dirtyFormat = new[]
                            {
                                "{0}.word.word",
                                "{0}-word-word",
                                "{0} word word"
                            };

            foreach (var s in dirtyFormat)
            {
                var dirty = string.Format(s, word);
                dirty.CleanNewspaperTitle().Should().Be(word + "wordword");
            }
        }

        [Test]
        public void should_not_clean_trailing_a()
        {
            "Newspaper Title A".CleanNewspaperTitle().Should().Be("newspapertitlea");
        }

        [TestCase("3%", "3percent")]
        [TestCase("Newspaper Top & 100% Coding Developers", "newspapertop100percentcodingdevelopers")]
        [TestCase("Newspaper Title What's Your F@%king Deal?!", "newspapertitlewhatsyourfkingdeal")]
        public void should_replace_percent_sign_with_percent_following_numbers(string input, string expected)
        {
            input.CleanNewspaperTitle().Should().Be(expected);
        }
    }
}
