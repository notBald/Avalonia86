﻿using System;
using System.Collections.Generic;

namespace Avalonia86.Tools;

/// <summary>
/// Turns the progress of individual stages into a single 0 - 100 value.
/// </summary>
/// <remarks>
/// The calculator is given a plan: The stages that are expected to run, in the order they
/// will run, along with how much of the progress bar each should take. Weights are relative,
/// they do not have to add up to 100.
///
/// The plan is only a forecast, so it's safe for reality to deviate from it:
///  - Stages that turns out to be skipped are counted as done once a later stage reports in.
///  - Stages not in the plan are ignored.
///  - The value never goes backwards, and never outside 0 - 100.
///
/// Not thread safe. Intended to be used from the one thread doing the work.
/// </remarks>
public sealed class ProgressCalculator
{
    /// <summary>
    /// Smaller changes than this isn't visible, so there's no point in reporting them.
    /// </summary>
    private const double MIN_CHANGE = 0.1;

    //Start and size of each stage, in percent.
    private readonly Dictionary<UpdateStage, (double Start, double Size)> _stages = new();
    private readonly Action<double> _report;
    private double _current, _last_reported;

    /// <param name="plan">Stages in the order they will run, with their relative weight</param>
    /// <param name="report">Called with the new progress, from 0 to 100</param>
    public ProgressCalculator(IReadOnlyList<(UpdateStage Stage, double Weight)> plan, Action<double> report)
    {
        _report = report;

        double total = 0;
        foreach (var (_, weight) in plan)
            total += weight;

        double start = 0;
        foreach (var (stage, weight) in plan)
        {
            double size = weight / total * 100;
            _stages.Add(stage, (start, size));
            start += size;
        }
    }

    /// <summary>
    /// Reports how far a stage has gotten.
    /// </summary>
    /// <param name="stage">The stage being worked on</param>
    /// <param name="done">Amount done (e.g., bytes downloaded or files processed)</param>
    /// <param name="total">Total amount. Can be an estimate, or zero if there's nothing to do.</param>
    public void Report(UpdateStage stage, double done, double total)
    {
        if (!_stages.TryGetValue(stage, out var s))
            return;

        double fraction = total > 0 ? Math.Clamp(done / total, 0, 1) : 1;
        MoveTo(s.Start + s.Size * fraction);
    }

    /// <summary>
    /// The stage is finished, regardless of what has been reported.
    /// </summary>
    public void Complete(UpdateStage stage) => Report(stage, 1, 1);

    /// <summary>
    /// The whole job is finished.
    /// </summary>
    public void CompleteAll()
    {
        _current = 100;
        _last_reported = 100;
        _report(100);
    }

    private void MoveTo(double value)
    {
        _current = Math.Max(_current, Math.Min(value, 100));

        if (_current - _last_reported >= MIN_CHANGE)
        {
            _last_reported = _current;
            _report(_current);
        }
    }
}
