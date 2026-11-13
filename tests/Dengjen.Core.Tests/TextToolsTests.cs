using Dengjen.Core;

namespace Dengjen.Core.Tests;

public class TextToolsTests
{
    [Fact]
    public void Native_library_matches_the_abi_the_app_was_built_against()
    {
        Assert.True(TextTools.NativeLibraryMatches());
    }

    [Fact]
    public void Sentences_are_ranges_in_the_dotnet_string()
    {
        const string text = "Silav 👋. Baş e.";
        var sentences = TextTools.Sentences(text);
        Assert.Equal([new SentenceRange(0, 9), new SentenceRange(10, 6)], sentences);
        Assert.Equal("Baş e.", sentences[1].TextOf(text));
    }

    [Fact]
    public void A_nul_inside_the_text_does_not_shift_the_ranges()
    {
        const string text = "Yek\0. Du.";
        var sentences = TextTools.Sentences(text);
        Assert.Equal("Du.", sentences[^1].TextOf(text));
    }

    [Fact]
    public void Empty_text_has_no_sentences()
    {
        Assert.Empty(TextTools.Sentences("   "));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 1)]
    [InlineData(6, 1)]
    [InlineData(12, -1)]
    public void Sentence_at_finds_the_sentence_under_or_after_the_caret(int caret, int expected)
    {
        Assert.Equal(expected, TextTools.SentenceAt(TextTools.Sentences("Yek. Du. Sê."), caret));
    }

    [Fact]
    public void Read_file_returns_the_visible_text_of_html()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dengjen-{Guid.NewGuid():N}.html");
        File.WriteAllText(path, "<p>Roj <b>baş</b>.</p><p>Silav.</p>");
        try
        {
            Assert.Equal("Roj baş.\nSilav.", TextTools.ReadFile(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Read_file_reports_the_error_code()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"dengjen-{Guid.NewGuid():N}.txt");
        Assert.Equal(DengjenException.Io, Assert.Throws<DengjenException>(() => TextTools.ReadFile(missing)).Code);
        Assert.Equal(
            DengjenException.UnsupportedFormat,
            Assert.Throws<DengjenException>(() => TextTools.ReadFile("book.pdf")).Code);
    }
}
