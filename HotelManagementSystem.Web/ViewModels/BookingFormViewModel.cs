using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HotelManagementSystem.Web.ViewModels;

public sealed class BookingFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Display(Name = "Room")]
    public int RoomId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly CheckInDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    public DateOnly CheckOutDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [DataType(DataType.DateTime)]
    public DateTime CheckInDateTime { get; set; } = DateTime.Now;

    [DataType(DataType.DateTime)]
    public DateTime CheckOutDateTime { get; set; } = DateTime.Now.AddDays(1);

    [Range(0, 999999)]
    public decimal AdvanceAmount { get; set; }

    public List<BookingGuestInputModel> Guests { get; set; } = [];

    public List<SelectListItem> Customers { get; set; } = [];
    public List<SelectListItem> Rooms { get; set; } = [];
}
