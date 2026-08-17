using Shouldly;
using VoiceInterviewer.Domain.Text;

namespace VoiceInterviewer.Domain.Tests.Text;

public class SentenceChunkerTests
{
    [Fact]
    public void Feed_WithFullSentenceAndTrailingSpaceInOneCall_ReturnsThatSentence()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Feed("Tell me about yourself. ");

        sentences.ShouldBe(["Tell me about yourself."]);
    }

    [Fact]
    public void Feed_WhenSentenceSplitAcrossMultipleTokens_ReturnsSentenceOnlyOnceWhitespaceArrives()
    {
        var chunker = new SentenceChunker();

        chunker.Feed("Tell").ShouldBeEmpty();
        chunker.Feed(" me").ShouldBeEmpty();
        chunker.Feed(" about yourself.").ShouldBeEmpty();
        var sentences = chunker.Feed(" Next question");

        sentences.ShouldBe(["Tell me about yourself."]);
    }

    [Fact]
    public void Feed_WithMultipleCompleteSentencesInOneCall_ReturnsAllOfThem()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Feed("First sentence. Second sentence! Third pending");

        sentences.ShouldBe(["First sentence.", "Second sentence!"]);
    }

    [Fact]
    public void Feed_TerminatorAtEndOfBufferWithNothingAfter_DoesNotSplitYet()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Feed("Tell me about yourself.");

        sentences.ShouldBeEmpty();
    }

    [Fact]
    public void Flush_ReturnsTrailingTextNotYetTerminated()
    {
        var chunker = new SentenceChunker();
        chunker.Feed("Tell me about yourself.");

        var trailing = chunker.Flush();

        trailing.ShouldBe("Tell me about yourself.");
    }

    [Fact]
    public void Flush_WhenBufferAlreadyEmpty_ReturnsNull()
    {
        var chunker = new SentenceChunker();
        chunker.Feed("Complete sentence. ");

        chunker.Flush().ShouldBeNull();
    }

    [Fact]
    public void Feed_TerminatorNotFollowedByWhitespace_DoesNotSplit()
    {
        var chunker = new SentenceChunker();

        var sentences = chunker.Feed("A price of 3.5 units");

        sentences.ShouldBeEmpty();
    }
}
