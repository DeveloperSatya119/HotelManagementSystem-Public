using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HotelManagementSystem.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminController(HotelDbContext context, IConfiguration configuration, IWebHostEnvironment environment) : Controller
{
    private const string SmtpServerKey = "PasswordEmail:SmtpServer";
    private const string SmtpPortKey = "PasswordEmail:Port";
    private const string SmtpSenderEmailKey = "PasswordEmail:SenderEmail";
    private const string SmtpSenderPasswordKey = "PasswordEmail:SenderPassword";
    private const string SmtpEnableSslKey = "PasswordEmail:EnableSsl";
    private const string OtpSubjectKey = "PasswordEmail:OtpSubject";
    private const string OtpBodyKey = "PasswordEmail:OtpBody";
    private const string InvoiceSubjectKey = "PasswordEmail:InvoiceSubject";
    private const string InvoiceBodyKey = "PasswordEmail:InvoiceBody";
    private const string DefaultOtpBody = """
        Dear {FullName},

        Your password reset OTP is {Otp}.
        This OTP is valid for 10 minutes.

        If you did not request this password reset, contact the administrator.
        """;
    private const string DefaultInvoiceBody = """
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

    private static readonly Regex LogEntryRegex = new(
        @"^(?<timestamp>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} [+-]\d{2}:\d{2}) \[(?<level>[A-Z]{3})\] (?<message>.*)$",
        RegexOptions.Compiled);

    private static readonly Regex RequestPathRegex = new(
        @"HTTP [A-Z]+ (?<path>/\S*) responded",
        RegexOptions.Compiled);

    public async Task<IActionResult> AuditLogs(string? q)
    {
        var query = context.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(log => log.Action.Contains(q) || log.EntityName.Contains(q) || (log.UserName != null && log.UserName.Contains(q)));
        }

        ViewBag.Query = q;
        return View(await query.OrderByDescending(log => log.CreatedAt).Take(250).ToListAsync());
    }

    public IActionResult ExceptionLogs(string? q)
    {
        var logs = ReadExceptionLogsFromFiles();

        if (!string.IsNullOrWhiteSpace(q))
        {
            logs = logs
                .Where(log =>
                    log.Message.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    log.Details.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    log.Controller.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    log.Action.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    log.RequestPath.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    log.FileName.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        ViewBag.Query = q;
        return View(logs.OrderByDescending(log => log.LoggedAt).Take(500).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteExceptionLog(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !TryDecodeLogKey(key, out var fileName, out var loggedAt, out var message))
        {
            TempData["Message"] = "Invalid log row selected.";
            return RedirectToAction(nameof(ExceptionLogs));
        }

        try
        {
            var deleted = DeleteExceptionLogFromFile(fileName, loggedAt, message);
            TempData[deleted ? "Success" : "Message"] = deleted
                ? "Exception log row deleted successfully."
                : "Exception log row was not found.";
        }
        catch (IOException)
        {
            TempData["Message"] = "This log file is currently in use. Try again after the app writes the next log file or after restarting the app.";
        }
        catch (UnauthorizedAccessException)
        {
            TempData["Message"] = "The application does not have permission to update this log file.";
        }

        return RedirectToAction(nameof(ExceptionLogs));
    }

    public IActionResult Database()
    {
        var backupPath = Path.Combine(environment.ContentRootPath, "App_Data", "Backups");
        Directory.CreateDirectory(backupPath);
        var backupFiles = Directory.GetFiles(backupPath, "*.bak")
            .OrderByDescending(System.IO.File.GetLastWriteTime)
            .ToList();
        ViewBag.Backups = backupFiles.Select(file => Path.GetFileName(file)!).ToList();
        ViewBag.BackupPaths = backupFiles.ToDictionary(file => Path.GetFileName(file)!, file => file);

        return View();
    }

    public async Task<IActionResult> EmailSettings()
    {
        var settings = await GetSettingsAsync();
        return View(new EmailSettingsViewModel
        {
            SmtpServer = settings.GetValueOrDefault(SmtpServerKey) ?? string.Empty,
            Port = int.TryParse(settings.GetValueOrDefault(SmtpPortKey), out var port) ? port : 587,
            SenderEmail = settings.GetValueOrDefault(SmtpSenderEmailKey) ?? string.Empty,
            EnableSsl = !bool.TryParse(settings.GetValueOrDefault(SmtpEnableSslKey), out var enableSsl) || enableSsl,
            OtpSubject = settings.GetValueOrDefault(OtpSubjectKey) ?? "Password reset OTP",
            OtpBody = settings.GetValueOrDefault(OtpBodyKey) ?? DefaultOtpBody,
            InvoiceSubject = settings.GetValueOrDefault(InvoiceSubjectKey) ?? "Invoice {InvoiceNo}",
            InvoiceBody = settings.GetValueOrDefault(InvoiceBodyKey) ?? DefaultInvoiceBody
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailSettings(EmailSettingsViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await SaveSettingAsync(SmtpServerKey, model.SmtpServer.Trim());
        await SaveSettingAsync(SmtpPortKey, model.Port.ToString(CultureInfo.InvariantCulture));
        await SaveSettingAsync(SmtpSenderEmailKey, model.SenderEmail.Trim());
        await SaveSettingAsync(SmtpEnableSslKey, model.EnableSsl.ToString());
        await SaveSettingAsync(OtpSubjectKey, model.OtpSubject.Trim());
        await SaveSettingAsync(OtpBodyKey, model.OtpBody.Trim());
        await SaveSettingAsync(InvoiceSubjectKey, model.InvoiceSubject.Trim());
        await SaveSettingAsync(InvoiceBodyKey, model.InvoiceBody.Trim());
        if (!string.IsNullOrWhiteSpace(model.SenderPassword))
        {
            await SaveSettingAsync(SmtpSenderPasswordKey, model.SenderPassword);
        }

        await context.SaveChangesAsync();
        TempData["Success"] = "Email settings saved successfully.";
        return RedirectToAction(nameof(EmailSettings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Backup()
    {
        var backupPath = Path.Combine(environment.ContentRootPath, "App_Data", "Backups");
        Directory.CreateDirectory(backupPath);

        var fileName = $"HotelManagementSystem-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
        var fullPath = Path.Combine(backupPath, fileName);

        await using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        await connection.OpenAsync();

        await using var command = new SqlCommand("BACKUP DATABASE [HotelManagementSystem] TO DISK = @BackupPath WITH INIT", connection);
        command.Parameters.AddWithValue("@BackupPath", fullPath);
        command.CommandTimeout = 120;
        await command.ExecuteNonQueryAsync();

        TempData["Message"] = $"Backup created: {fileName}";
        TempData["BackupPath"] = fullPath;

        return RedirectToAction(nameof(Database));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(string fileName)
    {
        fileName = Path.GetFileName(fileName);
        var backupPath = Path.Combine(environment.ContentRootPath, "App_Data", "Backups", fileName);
        if (!System.IO.File.Exists(backupPath))
        {
            TempData["Message"] = "Backup file not found.";
            return RedirectToAction(nameof(Database));
        }

        var builder = new SqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection"))
        {
            InitialCatalog = "master"
        };

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        try
        {
            var (dataLogicalName, logLogicalName) = await GetBackupLogicalNamesAsync(connection, backupPath);
            var databaseFilesPath = Path.Combine(environment.ContentRootPath, "App_Data", "DatabaseFiles");
            Directory.CreateDirectory(databaseFilesPath);

            var dataFilePath = Path.Combine(databaseFilesPath, "HotelManagementSystem.mdf");
            var logFilePath = Path.Combine(databaseFilesPath, "HotelManagementSystem_log.ldf");

            var commandText = $"""
                ALTER DATABASE [HotelManagementSystem] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                RESTORE DATABASE [HotelManagementSystem]
                FROM DISK = N'{SqlLiteral(backupPath)}'
                WITH REPLACE,
                    MOVE N'{SqlLiteral(dataLogicalName)}' TO N'{SqlLiteral(dataFilePath)}',
                    MOVE N'{SqlLiteral(logLogicalName)}' TO N'{SqlLiteral(logFilePath)}';
                ALTER DATABASE [HotelManagementSystem] SET MULTI_USER;
                """;

            await using var command = new SqlCommand(commandText, connection);
            command.CommandTimeout = 120;
            await command.ExecuteNonQueryAsync();

            TempData["Message"] = $"Database restored from: {fileName}";
        }
        catch (SqlException ex)
        {
            await TrySetDatabaseMultiUserAsync(connection);
            TempData["Message"] = $"Restore failed: {ex.Message}";
        }
        catch (InvalidOperationException ex)
        {
            await TrySetDatabaseMultiUserAsync(connection);
            TempData["Message"] = $"Restore failed: {ex.Message}";
        }

        return RedirectToAction(nameof(Database));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteBackup(string fileName)
    {
        var backupPath = Path.Combine(environment.ContentRootPath, "App_Data", "Backups", Path.GetFileName(fileName));
        if (System.IO.File.Exists(backupPath))
        {
            System.IO.File.Delete(backupPath);
            TempData["Message"] = $"Backup deleted: {Path.GetFileName(fileName)}";
        }
        else
        {
            TempData["Message"] = "Backup file not found.";
        }

        return RedirectToAction(nameof(Database));
    }

    private static async Task<(string DataLogicalName, string LogLogicalName)> GetBackupLogicalNamesAsync(SqlConnection connection, string backupPath)
    {
        var commandText = $"RESTORE FILELISTONLY FROM DISK = N'{SqlLiteral(backupPath)}'";

        await using var command = new SqlCommand(commandText, connection);
        command.CommandTimeout = 120;
        await using var reader = await command.ExecuteReaderAsync();

        string? dataLogicalName = null;
        string? logLogicalName = null;

        while (await reader.ReadAsync())
        {
            var logicalName = reader["LogicalName"]?.ToString();
            var fileType = reader["Type"]?.ToString();

            if (string.IsNullOrWhiteSpace(logicalName))
            {
                continue;
            }

            if (fileType == "D")
            {
                dataLogicalName = logicalName;
            }
            else if (fileType == "L")
            {
                logLogicalName = logicalName;
            }
        }

        if (dataLogicalName is null || logLogicalName is null)
        {
            throw new InvalidOperationException("The selected backup does not contain both data and log files.");
        }

        return (dataLogicalName, logLogicalName);
    }

    private static async Task TrySetDatabaseMultiUserAsync(SqlConnection connection)
    {
        try
        {
            await using var command = new SqlCommand("ALTER DATABASE [HotelManagementSystem] SET MULTI_USER;", connection);
            command.CommandTimeout = 30;
            await command.ExecuteNonQueryAsync();
        }
        catch (SqlException)
        {
            // Keep the original restore error visible to the user.
        }
    }

    private async Task<Dictionary<string, string>> GetSettingsAsync()
    {
        return await context.ApplicationSettings
            .AsNoTracking()
            .Where(setting => setting.Key.StartsWith("PasswordEmail:"))
            .ToDictionaryAsync(setting => setting.Key, setting => setting.Value);
    }

    private async Task SaveSettingAsync(string key, string value)
    {
        var setting = await context.ApplicationSettings.FirstOrDefaultAsync(item => item.Key == key);
        if (setting is null)
        {
            context.ApplicationSettings.Add(new ApplicationSetting
            {
                Key = key,
                Value = value
            });
            return;
        }

        setting.Value = value;
    }

    private static string SqlLiteral(string value)
    {
        return value.Replace("'", "''");
    }

    private List<ExceptionLogViewModel> ReadExceptionLogsFromFiles()
    {
        var logsPath = Path.Combine(environment.ContentRootPath, "Logs");
        if (!Directory.Exists(logsPath))
        {
            return [];
        }

        var entries = new List<ExceptionLogViewModel>();
        var id = 1;

        foreach (var file in Directory.GetFiles(logsPath, "app-log*.txt").OrderBy(System.IO.File.GetLastWriteTime))
        {
            var currentHeader = string.Empty;
            var currentLevel = string.Empty;
            var currentLoggedAt = DateTimeOffset.MinValue;
            var currentDetails = new List<string>();

            foreach (var line in ReadLogLines(file))
            {
                var match = LogEntryRegex.Match(line);
                if (match.Success)
                {
                    AddCurrentEntry();
                    currentHeader = match.Groups["message"].Value;
                    currentLevel = match.Groups["level"].Value;
                    currentLoggedAt = DateTimeOffset.ParseExact(
                        match.Groups["timestamp"].Value,
                        "yyyy-MM-dd HH:mm:ss.fff zzz",
                        CultureInfo.InvariantCulture);
                    currentDetails.Clear();
                }
                else if (!string.IsNullOrWhiteSpace(currentHeader))
                {
                    currentDetails.Add(line);
                }
            }

            AddCurrentEntry();

            void AddCurrentEntry()
            {
                if (string.IsNullOrWhiteSpace(currentHeader))
                {
                    return;
                }

                var details = string.Join(Environment.NewLine, currentDetails).Trim();
                var combined = $"{currentHeader}{Environment.NewLine}{details}";
                var isException = currentLevel == "ERR" ||
                                  details.Contains("Exception", StringComparison.OrdinalIgnoreCase) ||
                                  details.Contains("Unhandled", StringComparison.OrdinalIgnoreCase) ||
                                  currentHeader.Contains("Unhandled", StringComparison.OrdinalIgnoreCase);

                if (!isException)
                {
                    return;
                }

                var requestPath = ExtractRequestPath(combined);
                var (controller, action) = ExtractControllerAction(requestPath);

                entries.Add(new ExceptionLogViewModel
                {
                    Id = id++,
                    DeleteKey = EncodeLogKey(Path.GetFileName(file), currentLoggedAt, currentHeader),
                    LoggedAt = currentLoggedAt,
                    Level = currentLevel == "ERR" ? "Error" : currentLevel,
                    Message = currentHeader,
                    Details = string.IsNullOrWhiteSpace(details) ? currentHeader : details,
                    FileName = Path.GetFileName(file),
                    ExceptionType = ExtractExceptionType(combined),
                    Controller = controller,
                    Action = action,
                    RequestPath = requestPath,
                    RequestMethod = ExtractRequestMethod(combined),
                    QueryString = ExtractQueryString(requestPath),
                    UserName = "Text File"
                });
            }
        }

        return entries;
    }

    private bool DeleteExceptionLogFromFile(string fileName, DateTimeOffset loggedAt, string message)
    {
        var logsPath = Path.Combine(environment.ContentRootPath, "Logs");
        var file = Path.Combine(logsPath, Path.GetFileName(fileName));
        if (!System.IO.File.Exists(file))
        {
            return false;
        }

        var outputLines = new List<string>();
        var currentBlock = new List<string>();
        var currentLoggedAt = DateTimeOffset.MinValue;
        var currentMessage = string.Empty;
        var deleted = false;

        foreach (var line in ReadLogLines(file))
        {
            var match = LogEntryRegex.Match(line);
            if (match.Success)
            {
                FlushCurrentBlock();
                currentBlock.Clear();
                currentLoggedAt = DateTimeOffset.ParseExact(
                    match.Groups["timestamp"].Value,
                    "yyyy-MM-dd HH:mm:ss.fff zzz",
                    CultureInfo.InvariantCulture);
                currentMessage = match.Groups["message"].Value;
            }

            currentBlock.Add(line);
        }

        FlushCurrentBlock();

        if (!deleted)
        {
            return false;
        }

        System.IO.File.WriteAllLines(file, outputLines);
        return true;

        void FlushCurrentBlock()
        {
            if (currentBlock.Count == 0)
            {
                return;
            }

            if (!deleted && currentLoggedAt == loggedAt && currentMessage == message)
            {
                deleted = true;
                return;
            }

            outputLines.AddRange(currentBlock);
        }
    }

    private static IEnumerable<string> ReadLogLines(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);

        while (reader.ReadLine() is { } line)
        {
            yield return line;
        }
    }

    private static string EncodeLogKey(string fileName, DateTimeOffset loggedAt, string message)
    {
        var key = $"{fileName}\n{loggedAt:O}\n{message}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(key));
    }

    private static bool TryDecodeLogKey(string key, out string fileName, out DateTimeOffset loggedAt, out string message)
    {
        fileName = string.Empty;
        loggedAt = DateTimeOffset.MinValue;
        message = string.Empty;

        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(key));
            var parts = decoded.Split('\n', 3);
            if (parts.Length != 3 || !DateTimeOffset.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out loggedAt))
            {
                return false;
            }

            fileName = Path.GetFileName(parts[0]);
            message = parts[2];
            return !string.IsNullOrWhiteSpace(fileName) && !string.IsNullOrWhiteSpace(message);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string ExtractRequestPath(string logText)
    {
        var match = RequestPathRegex.Match(logText);
        return match.Success ? match.Groups["path"].Value : string.Empty;
    }

    private static string ExtractRequestMethod(string logText)
    {
        var match = Regex.Match(logText, @"HTTP (?<method>[A-Z]+) /\S* responded");
        return match.Success ? match.Groups["method"].Value : string.Empty;
    }

    private static string ExtractQueryString(string requestPath)
    {
        var queryIndex = requestPath.IndexOf('?', StringComparison.Ordinal);
        return queryIndex >= 0 ? requestPath[queryIndex..] : string.Empty;
    }

    private static string ExtractExceptionType(string logText)
    {
        var match = Regex.Match(logText, @"(?<type>[A-Za-z0-9_.]+Exception)");
        return match.Success ? match.Groups["type"].Value : string.Empty;
    }

    private static (string Controller, string Action) ExtractControllerAction(string requestPath)
    {
        var path = requestPath.Split('?', 2)[0];
        var pathParts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (pathParts.Length >= 2)
        {
            return (pathParts[0], pathParts[1]);
        }

        if (pathParts.Length == 1)
        {
            return (pathParts[0], "Index");
        }

        return ("Unknown", "Unknown");
    }

}
