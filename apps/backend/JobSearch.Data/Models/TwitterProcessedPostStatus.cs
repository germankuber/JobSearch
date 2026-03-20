namespace JobSearch.Data.Models;

public enum TwitterProcessedPostStatus
{
    Executed,
    PendingApproval,
    Approved,
    Rejected,
    EmptyText,
    FilteredByKeywords,
    FilteredByAi
}
