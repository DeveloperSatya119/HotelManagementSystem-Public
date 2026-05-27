using HotelManagementSystem.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HotelManagementSystem.Web.ViewModels;

public sealed class RoomFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string RoomNumber { get; set; } = string.Empty;

    [Range(0, 200)]
    public int Floor { get; set; }

    [Range(1, 999999)]
    public decimal RatePerNight { get; set; }

    [Range(1, 20)]
    public int MaxOccupancy { get; set; } = 2;

    [StringLength(80)]
    public string BedType { get; set; } = string.Empty;

    [StringLength(80)]
    public string? DoorLockCode { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public RoomStatus Status { get; set; } = RoomStatus.Available;

    [Display(Name = "Room Type")]
    public int RoomTypeId { get; set; }

    public List<SelectListItem> RoomTypes { get; set; } = [];
}
