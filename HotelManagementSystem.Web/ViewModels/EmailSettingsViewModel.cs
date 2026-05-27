using System.ComponentModel.DataAnnotations;

namespace HotelManagementSystem.Web.ViewModels;

public sealed class EmailSettingsViewModel
{
    [Required]
    [Display(Name = "SMTP Server")]
    public string SmtpServer { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    [Required]
    [EmailAddress]
    [Display(Name = "Sender Email")]
    public string SenderEmail { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Sender Password")]
    public string? SenderPassword { get; set; }

    [Display(Name = "Enable SSL")]
    public bool EnableSsl { get; set; } = true;

    [Required]
    [Display(Name = "OTP Email Subject")]
    public string OtpSubject { get; set; } = "Password reset OTP";

    [Required]
    [Display(Name = "OTP Email Body")]
    public string OtpBody { get; set; } = """
        Dear {FullName},

        Your password reset OTP is {Otp}.
        This OTP is valid for 10 minutes.

        If you did not request this password reset, contact the administrator.
        """;

    [Required]
    [Display(Name = "Invoice Email Subject")]
    public string InvoiceSubject { get; set; } = "Invoice {InvoiceNo}";

    [Required]
    [Display(Name = "Invoice Email Body")]
    public string InvoiceBody { get; set; } = """
        Dear {FullName},

        Please find attached your invoice copy.

        Invoice No: {InvoiceNo}
        Customer ID: {CustomerId}
        Room No: {RoomNo}
        Check-In Date: {CheckInDate}
        Check-Out Date: {CheckOutDate}
        Restaurant Amount: {RestaurantAmount}
        Amenities Amount: {AmenitiesAmount}
        Tax Amount: {TaxAmount}
        Total Amount: {TotalAmount}
        Payment Mode: {PaymentMode}

        Thank you for staying with us.
        """;
}
