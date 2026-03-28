using System.ComponentModel.DataAnnotations;
using BlockBeat.Domain.Enums;

namespace BlockBeat.Application.DTOs;

public class CreatePriceAlertRequest
{
    [Required]
    public string AssetId { get; set; } = "";

    public decimal ThresholdUsd { get; set; }

    [Required]
    public PriceAlertDirection Direction { get; set; }

    public string? OwnerKey { get; set; }
}
