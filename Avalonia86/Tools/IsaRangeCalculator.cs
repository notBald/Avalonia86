using System;
using System.Collections.Generic;

namespace Avalonia86.Tools;

public sealed record IsaMemorySummary(
    uint ContinuousMemoryKb,
    uint EmsMemoryKb
);

public static class RangeCalculator
{
    public static IsaMemorySummary Calculate(
        uint baseSizeKb,
        IEnumerable<(int startKb, int sizeKb)> baseRanges,
        IEnumerable<uint> emsSizesKb)
    {
        uint emsTotal = 0;
        foreach (uint ems in emsSizesKb)
        {
            emsTotal += ems;
        }

        var intervals = new List<(int start, int end)>();

        if (baseSizeKb > 0)
        {
            intervals.Add((0, (int)baseSizeKb));
        }

        foreach (var (start, size) in baseRanges)
        {
            if (start < 0 || size <= 0)
                continue;

            long end = (long)start + size;
            int clampedEnd = end > int.MaxValue ? int.MaxValue : (int)end;
            intervals.Add((start, clampedEnd));
        }

        if (intervals.Count == 0)
        {
            return new IsaMemorySummary(0, emsTotal);
        }

        intervals.Sort((a, b) => a.start.CompareTo(b.start));

        // Find the first range that touches or covers 0
        int index = 0;
        while (index < intervals.Count && intervals[index].end <= 0)
        {
            index++;
        }

        if (index >= intervals.Count || intervals[index].start > 0)
        {
            return new IsaMemorySummary(0, emsTotal);
        }

        long currentEnd = intervals[index].end;

        for (int i = index + 1; i < intervals.Count; i++)
        {
            var (nextStart, nextEnd) = intervals[i];

            // Overlapping or adjacent range extends contiguous memory from 0
            if (nextStart <= currentEnd)
            {
                if (nextEnd > currentEnd)
                {
                    currentEnd = nextEnd;
                }
            }
            else
            {
                // Gap encountered: stop because we only want continuous memory from 0
                break;
            }
        }

        uint continuousKb = currentEnd <= 0 ? 0u : (uint)currentEnd;
        return new IsaMemorySummary(continuousKb, emsTotal);
    }
}