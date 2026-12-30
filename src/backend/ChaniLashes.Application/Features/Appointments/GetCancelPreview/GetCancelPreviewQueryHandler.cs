using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Security;
using ChaniLashes.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ChaniLashes.Application.Features.Appointments.GetCancelPreview;

public sealed class GetCancelPreviewQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetCancelPreviewQuery, CancelAppointmentPreviewDto>
{
    public async Task<CancelAppointmentPreviewDto> Handle(
        GetCancelPreviewQuery request,
        CancellationToken cancellationToken)
    {
        var tokenHash = CancellationTokenHelper.HashToken(request.Token);

        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.CancellationTokenHash == tokenHash, cancellationToken);

        if (appointment?.Service is null)
            throw new NotFoundException(
                "Link za otkazivanje nije validan ili termin ne postoji.",
                "appointment_not_found");

        return appointment.ToCancelPreviewDto(appointment.Service);
    }
}
