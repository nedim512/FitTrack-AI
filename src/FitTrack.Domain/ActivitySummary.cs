namespace FitTrack.Domain;

public sealed record ActivitySummary(
    DateOnly StartDate,
    DateOnly EndDate,
    int ActivityCount,
    int TotalMinutes,
    int ActiveDays);

public interface IActivityHistory
{
    Task<List<Activity>> ListAsync(DateOnly startDate, DateOnly endDate);
    Task<ActivitySummary> SummarizeAsync(DateOnly startDate, DateOnly endDate);
}
