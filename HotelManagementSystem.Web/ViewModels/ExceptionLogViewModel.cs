namespace HotelManagementSystem.Web.ViewModels;

public sealed class ExceptionLogViewModel
{
    public int Id { get; set; }
    public string DeleteKey { get; set; } = string.Empty;
    public DateTimeOffset LoggedAt { get; set; }
    public string Level { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Controller { get; set; } = "Unknown";
    public string Action { get; set; } = "Unknown";
    public string RequestPath { get; set; } = string.Empty;
    public string RequestMethod { get; set; } = string.Empty;
    public string QueryString { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string ExceptionType { get; set; } = string.Empty;
}
