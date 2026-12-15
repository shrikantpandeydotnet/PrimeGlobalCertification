using System.Data;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("client-search", limiter =>
    {
        limiter.PermitLimit = 60;
        limiter.Window = TimeSpan.FromMinutes(15);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseRouting();
app.UseRateLimiter();

var staticRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
var staticFiles = new PhysicalFileProvider(staticRoot);
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = staticFiles });
app.UseStaticFiles(new StaticFileOptions { FileProvider = staticFiles });

var schema = QuoteIdentifier(builder.Configuration["SQL_SCHEMA"], "dbo", "SQL_SCHEMA");
var table = QuoteIdentifier(builder.Configuration["SQL_TABLE"], "Certificates", "SQL_TABLE");
var columns = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["certificateNumber"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_CERTIFICATE_NO"], "CertificateNo", "SQL_COLUMN_CERTIFICATE_NO"),
    ["companyName"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_COMPANY_NAME"], "CompanyName", "SQL_COLUMN_COMPANY_NAME"),
    ["address"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_ADDRESS"], "Address", "SQL_COLUMN_ADDRESS"),
    ["country"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_COUNTRY"], "Country", "SQL_COLUMN_COUNTRY"),
    ["scope"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_SCOPE"], "Scope", "SQL_COLUMN_SCOPE"),
    ["standard"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_STANDARD"], "Standard", "SQL_COLUMN_STANDARD"),
    ["issueDate"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_ISSUE_DATE"], "IssueDate", "SQL_COLUMN_ISSUE_DATE"),
    ["expireDate"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_EXPIRE_DATE"], "ExpireDate", "SQL_COLUMN_EXPIRE_DATE"),
    ["status"] = QuoteIdentifier(builder.Configuration["SQL_COLUMN_STATUS"], "Status", "SQL_COLUMN_STATUS")
};

var certificateQuery = $"""
    SELECT TOP (1)
        {columns["certificateNumber"]} AS [certificateNumber],
        {columns["companyName"]} AS [companyName],
        {columns["address"]} AS [address],
        {columns["country"]} AS [country],
        {columns["scope"]} AS [scope],
        {columns["standard"]} AS [standard],
        CONVERT(varchar(10), {columns["issueDate"]}, 105) AS [issueDate],
        CONVERT(varchar(10), {columns["expireDate"]}, 105) AS [expireDate],
        {columns["status"]} AS [status]
    FROM {schema}.{table}
    WHERE {columns["certificateNumber"]} = @certificateNumber;
    """;

app.MapGet("/api/client-search", async (string? certificateNumber, IConfiguration configuration, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(certificateNumber) || certificateNumber.Length > 100 || certificateNumber.Any(char.IsControl))
    {
        return Results.BadRequest(new { error = "Enter a valid certificate number." });
    }

    var connectionString = configuration.GetConnectionString("ShrineGlobalCertification");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        logger.LogError("Missing ConnectionStrings:ShrineGlobalCertification configuration.");
        return Results.Json(new { error = "Certificate search is temporarily unavailable." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    try
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(certificateQuery, connection);
        command.Parameters.Add("@certificateNumber", SqlDbType.NVarChar, 100).Value = certificateNumber.Trim();

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return Results.NotFound(new { error = "Certificate not found." });
        }

        var certificate = new CertificateDetails(
            ReadNullableString(reader, "certificateNumber"),
            ReadNullableString(reader, "companyName"),
            ReadNullableString(reader, "address"),
            ReadNullableString(reader, "country"),
            ReadNullableString(reader, "scope"),
            ReadNullableString(reader, "standard"),
            ReadNullableString(reader, "issueDate"),
            ReadNullableString(reader, "expireDate"),
            ReadNullableString(reader, "status"));

        return Results.Ok(new { certificate });
    }
    catch (Exception exception) when (exception is SqlException or ArgumentException or InvalidOperationException)
    {
        // Log only a code/type, never the connection string, exception message, or password.
        var errorCode = exception is SqlException sqlException
            ? sqlException.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : exception.GetType().Name;
        logger.LogError("Client certificate lookup failed. Error code: {ErrorCode}", errorCode);
        return Results.Json(new { error = "Certificate search is temporarily unavailable." }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).RequireRateLimiting("client-search");

app.Run();

static string QuoteIdentifier(string? configuredValue, string defaultValue, string settingName)
{
    var value = string.IsNullOrWhiteSpace(configuredValue) ? defaultValue : configuredValue;
    if (!Regex.IsMatch(value, "^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant))
    {
        throw new InvalidOperationException($"Invalid SQL identifier configured in {settingName}.");
    }

    return $"[{value}]";
}

static string? ReadNullableString(SqlDataReader reader, string columnName)
{
    var value = reader[columnName];
    return value is DBNull ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
}

sealed record CertificateDetails(
    string? CertificateNumber,
    string? CompanyName,
    string? Address,
    string? Country,
    string? Scope,
    string? Standard,
    string? IssueDate,
    string? ExpireDate,
    string? Status);
