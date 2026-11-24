using System.ComponentModel.DataAnnotations;

namespace QC_Spot.Pages;

public sealed class CancellationInput
{
    [Required]
    [Display(Name = "Reservation confirmation ID")]
    public Guid? ReservationId { get; set; }

    [Required, EmailAddress, StringLength(200)]
    [Display(Name = "Booking email")]
    public string Email { get; set; } = string.Empty;
}
