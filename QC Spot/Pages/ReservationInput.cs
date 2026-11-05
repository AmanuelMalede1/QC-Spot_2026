using System.ComponentModel.DataAnnotations;

namespace QC_Spot.Pages;

public sealed class ReservationInput
{
    [Required]
    public Guid ListingId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Your name")]
    public string FanName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(20)]
    [Display(Name = "Vehicle license plate")]
    public string LicensePlate { get; set; } = string.Empty;
}
