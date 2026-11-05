using System.ComponentModel.DataAnnotations;

namespace QC_Spot.Pages;

public sealed class RatingInput
{
    [Required]
    public Guid ReservationId { get; set; }

    [Range(1, 5)]
    public int Stars { get; set; }
}
