namespace InnoAndLogic.Scoring.Rules.Evaluation;

/// <summary>One check of a scorecard.</summary>
/// <param name="Number">The check's number on its scorecard, 1 to 16 (W-11).</param>
/// <param name="Name">The check's name for display.</param>
/// <param name="Figure">The value compared, in the price currency for amounts; null when it can't be computed.</param>
/// <param name="Threshold">The pass condition for display, such as "&lt; 0.5".</param>
/// <param name="Outcome">Pass, Fail or NotAvailable.</param>
public sealed record CheckResult(int Number, string Name, decimal? Figure, string Threshold, Common.CheckOutcome Outcome);
