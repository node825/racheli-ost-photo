using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Faq;

public interface IFaqItemRepository : IRepository<FaqItem>
{
    Task<IReadOnlyList<FaqItem>> GetAllAsync(CancellationToken cancellationToken);
}
