using System.ComponentModel.DataAnnotations;

namespace QC_Spot.Pages;

public sealed class IndexListingInput
{
    [Required, StringLength(100)]
    [Display(Name = "Your name")]
    public string HomeownerName { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Address { get; set; } = string.Empty;

    [Range(1, 100)]
    [Display(Name = "Spaces available")]
    public int TotalSpaces { get; set; } = 1;

    [Range(0, 100)]
    [Display(Name = "Walking distance (miles)")]
    public decimal WalkingDistance { get; set; }

    [Required]
    [Display(Name = "Home game")]
    public Guid GameId { get; set; }

    [Range(0, 10000)]
    [Display(Name = "Price per spot")]
    public decimal PricePerSpot { get; set; }
}
