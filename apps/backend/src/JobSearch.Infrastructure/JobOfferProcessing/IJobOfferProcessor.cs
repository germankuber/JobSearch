namespace JobSearch.Infrastructure.JobOfferProcessing;

public interface IJobOfferProcessor
{
    Task ProcessAsync(Guid jobOfferId, CancellationToken cancellationToken = default);
}
