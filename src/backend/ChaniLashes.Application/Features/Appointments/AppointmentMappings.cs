using System.Globalization;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Application.Features.Appointments.CancelAppointment;
using ChaniLashes.Application.Features.Appointments.CreateAppointment;
using ChaniLashes.Application.Features.Appointments.GetCancelPreview;
using ChaniLashes.Domain.Entities;
using ChaniLashes.Domain.Enums;

namespace ChaniLashes.Application.Features.Appointments;

public static class AppointmentMappings
{
    public static AppointmentDto ToDto(this Appointment appointment, Service service)
    {
        var treatmentEndUtc = appointment.StartAtUtc.AddMinutes(service.DurationMinutes);
        var localStart = SalonTimeZone.ToBelgradeLocal(appointment.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(treatmentEndUtc);

        return new AppointmentDto(
            Id: appointment.Id,
            ServiceId: appointment.ServiceId,
            ServiceName: service.Name,
            DurationMinutes: service.DurationMinutes,
            BufferMinutes: service.BufferMinutes,
            PriceRsd: service.PriceRsd,
            ClientFullName: appointment.ClientFullName,
            ClientPhone: appointment.ClientPhone,
            ClientEmail: appointment.ClientEmail,
            StartAtUtc: appointment.StartAtUtc,
            EndAtUtc: treatmentEndUtc,
            LocalDate: localStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            LocalStartTime: localStart.ToString("HH:mm", CultureInfo.InvariantCulture),
            LocalEndTime: localEnd.ToString("HH:mm", CultureInfo.InvariantCulture),
            Status: appointment.Status,
            CreatedAtUtc: appointment.CreatedAtUtc);
    }

    public static CancelAppointmentPreviewDto ToCancelPreviewDto(this Appointment appointment, Service service)
    {
        var treatmentEndUtc = appointment.StartAtUtc.AddMinutes(service.DurationMinutes);
        var localStart = SalonTimeZone.ToBelgradeLocal(appointment.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(treatmentEndUtc);

        return new CancelAppointmentPreviewDto(
            ServiceName: service.Name,
            LocalDate: localStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            LocalStartTime: localStart.ToString("HH:mm", CultureInfo.InvariantCulture),
            LocalEndTime: localEnd.ToString("HH:mm", CultureInfo.InvariantCulture),
            StartAtUtc: appointment.StartAtUtc,
            EndAtUtc: treatmentEndUtc,
            Status: appointment.Status,
            CanCancel: appointment.Status == AppointmentStatus.Confirmed);
    }

    public static CancelAppointmentResultDto ToCancelResultDto(this Appointment appointment, Service service)
    {
        var treatmentEndUtc = appointment.StartAtUtc.AddMinutes(service.DurationMinutes);
        var localStart = SalonTimeZone.ToBelgradeLocal(appointment.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(treatmentEndUtc);

        return new CancelAppointmentResultDto(
            ServiceName: service.Name,
            LocalDate: localStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            LocalStartTime: localStart.ToString("HH:mm", CultureInfo.InvariantCulture),
            LocalEndTime: localEnd.ToString("HH:mm", CultureInfo.InvariantCulture),
            Status: appointment.Status);
    }
}
