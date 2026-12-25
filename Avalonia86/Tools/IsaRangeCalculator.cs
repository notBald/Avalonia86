using System;
using System.Collections.Generic;
using System.Linq;

namespace Avalonia86.Tools;

/// <summary>
/// A range of memory addresses, in KB
/// </summary>
/// <param name="End">The first address after the range</param>
internal readonly record struct MemoryRange(int Start, int End);

internal enum MemoryProblemType
{
    /// <summary>
    /// There's a hole in the memory, with more memory after it. 86Box fills this in by itself, but
    /// a real machine would not find the memory after the hole.
    /// </summary>
    Gap,

    /// <summary>
    /// Two sources have memory at the same address, so some of it is wasted.
    /// </summary>
    Overlap,

    /// <summary>
    /// The card is not configured to do anything
    /// </summary>
    Unused
}

/// <summary>
/// Something odd about the memory configuration
/// </summary>
/// <param name="Range">The gap or overlap</param>
/// <param name="Card">Name of the card, or null for the motherboard. Not used for gaps.</param>
/// <param name="OtherCard">What the card overlaps with, or null for the motherboard</param>
internal sealed record MemoryProblem(MemoryProblemType Type, MemoryRange Range, string Card = null, string OtherCard = null);

/// <summary>
/// The memory of the whole machine, in KB
/// </summary>
/// <param name="TotalKb">
/// Memory on the motherboard, and what the cards add to it. EMS and upper memory isn't included.
/// </param>
/// <param name="ConventionalKb">Memory from 0 and up to the first hole</param>
/// <param name="ExtendedKb">Memory from 1024KB and up to the first hole</param>
/// <param name="UnknownCards">Cards we don't support, and that isn't included in any of the numbers</param>
internal sealed record IsaMemorySummary(
    int TotalKb,
    int ConventionalKb,
    int UpperKb,
    int ExtendedKb,
    int EmsKb,
    int SoftwareConfiguredKb,
    IReadOnlyList<MemoryProblem> Problems,
    IReadOnlyList<string> UnknownCards
);

/// <summary>
/// Puts together the memory from the motherboard and all the cards
/// </summary>
internal static class IsaRangeCalculator
{
    private sealed record Source(string Card, MemoryRange Range);

    public static IsaMemorySummary Calculate(int board_kb, IReadOnlyList<IsaCardMemory> cards, IReadOnlyList<string> unknown_cards)
    {
        var problems = new List<MemoryProblem>();

        //What the motherboard has between 640KB and 1024KB is hidden behind the video card and BIOS. We don't treat it
        //as usable, but it's still a part of the total.
        int hidden = Math.Clamp(board_kb, 640, 1024) - 640;

        var sources = new List<Source>();
        if (board_kb > 0)
            sources.Add(new(null, new(0, Math.Min(board_kb, 640))));
        if (board_kb > 1024)
            sources.Add(new(null, new(1024, board_kb)));

        foreach (var card in cards)
        {
            foreach (var range in card.Ranges)
                sources.Add(new(card.CardName, range));

            if (card.IsEmpty)
                problems.Add(new(MemoryProblemType.Unused, default, card.CardName));
        }

        sources.Sort((a, b) => a.Range.Start.CompareTo(b.Range.Start));

        var low = sources.Where(s => s.Range.Start < 1024).Select(s => s.Range).ToList();
        var high = sources.Where(s => s.Range.Start >= 1024).Select(s => s.Range).ToList();

        int conventional = FindEnd(0, low, problems);
        int extended = FindEnd(1024, high, problems) - 1024;
        FindOverlaps(sources, problems);

        return new(
            TotalKb: conventional + hidden + extended,
            ConventionalKb: conventional,
            UpperKb: CountUpper(low, conventional),
            ExtendedKb: extended,
            EmsKb: cards.Sum(c => c.EmsKb),
            SoftwareConfiguredKb: cards.Sum(c => c.SoftwareConfiguredKb),
            Problems: problems,
            UnknownCards: unknown_cards);
    }

    /// <summary>
    /// Finds where the memory ends, or the first hole in it.
    /// </summary>
    /// <param name="ranges">Must be sorted</param>
    private static int FindEnd(int start, List<MemoryRange> ranges, List<MemoryProblem> problems)
    {
        int end = start;
        int? first_hole = null;

        foreach (var range in ranges)
        {
            if (range.Start > end)
            {
                //Upper memory is supposed to be on its own.
                if (range.Start >= 640 && range.Start < 1024)
                    break;

                first_hole ??= end;
                problems.Add(new(MemoryProblemType.Gap, new(end, range.Start)));
            }

            end = Math.Max(end, range.End);
        }

        return first_hole ?? end;
    }

    /// <summary>
    /// Counts memory above 640KB that isn't already counted as conventional memory
    /// </summary>
    /// <param name="ranges">Must be sorted</param>
    private static int CountUpper(List<MemoryRange> ranges, int conventional)
    {
        int count = 0;
        int end = Math.Max(640, conventional);

        foreach (var range in ranges)
        {
            count += Math.Max(0, range.End - Math.Max(range.Start, end));
            end = Math.Max(end, range.End);
        }

        return count;
    }

    private static void FindOverlaps(List<Source> sources, List<MemoryProblem> problems)
    {
        for (int i = 0; i < sources.Count; i++)
        {
            for (int j = i + 1; j < sources.Count; j++)
            {
                var (a, b) = (sources[i], sources[j]);
                int start = Math.Max(a.Range.Start, b.Range.Start);
                int end = Math.Min(a.Range.End, b.Range.End);

                if (start < end)
                {
                    //The motherboard is always put last
                    if (a.Card == null)
                        (a, b) = (b, a);

                    problems.Add(new(MemoryProblemType.Overlap, new(start, end), a.Card, b.Card));
                }
            }
        }
    }
}
