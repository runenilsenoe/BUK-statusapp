namespace BukStatus.Core.Pot;

// Only aggregate values are serialized here. Club membership is kept separately for access checks.
public sealed class OverviewPublication
{
    public int ClubId { get; set; }
    public string ClubName { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; }
    public string SummaryJson { get; set; } = "";
    public List<OverviewViewer> Viewers { get; set; } = [];
}
public sealed class OverviewViewer
{
    public int ClubId { get; set; }
    public int PersonId { get; set; }
}
public sealed record OverviewSummary(decimal BukPercent, decimal? SamvirkPercent, decimal? CombinedPercent,
    decimal? Total, decimal? Revenue, decimal? Operations, decimal Extra, decimal[] Milestones);
