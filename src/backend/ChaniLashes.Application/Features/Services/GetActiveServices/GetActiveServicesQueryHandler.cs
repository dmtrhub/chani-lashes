using ChaniLashes.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Application.Features.Services.GetActiveServices;

public sealed class GetActiveServicesQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetActiveServicesQuery, IReadOnlyList<ServiceDto>>
{
    public async Task<IReadOnlyList<ServiceDto>> Handle(
        GetActiveServicesQuery request,
        CancellationToken cancellationToken)
    {
        var services = await dbContext.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.PriceRsd)
            .ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

        return services.Select(s => s.ToDto()).ToList();
    }
}
