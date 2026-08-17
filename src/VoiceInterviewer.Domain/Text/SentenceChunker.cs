using System.Text;

namespace VoiceInterviewer.Domain.Text;

public sealed class SentenceChunker
{
    private static readonly char[] Terminators = ['.', '!', '?'];

    private readonly StringBuilder _buffer = new();

    // A terminator only counts as a sentence boundary when it is followed by whitespace already
    // present in the buffer — a terminator sitting at the very end of the buffer-so-far is left
    // pending, since a later token might turn it out to be an abbreviation/decimal rather than a
    // real sentence end. The true trailing sentence (nothing ever follows it) is caught by Flush().
    // This is a simple heuristic, not real NLP: decimals ("3.5") or abbreviations ("Mr. Smith") can
    // still split early if whitespace follows within the buffer. Acceptable for interview prose.
    public IReadOnlyList<string> Feed(string token)
    {
        _buffer.Append(token);
        var text = _buffer.ToString();

        var sentences = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length - 1; i++)
        {
            if (Array.IndexOf(Terminators, text[i]) < 0 || !char.IsWhiteSpace(text[i + 1]))
            {
                continue;
            }

            var sentence = text[start..(i + 1)].Trim();
            if (sentence.Length > 0)
            {
                sentences.Add(sentence);
            }

            start = i + 1;
        }

        _buffer.Clear();
        _buffer.Append(text[start..]);

        return sentences;
    }

    public string? Flush()
    {
        var remaining = _buffer.ToString().Trim();
        _buffer.Clear();
        return remaining.Length > 0 ? remaining : null;
    }
}
