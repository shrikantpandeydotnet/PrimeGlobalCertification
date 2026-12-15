# ShrineGlobalCertification client search

The static website and certificate lookup API run together as an ASP.NET Core 10 application. The API reads certificate records from SQL Server.

## Local development

1. Install the .NET 10 SDK and SQL Server.
2. Run `sql/client-search-sample.sql` in SQL Server Management Studio or Azure Data Studio to create a local `ShrineGlobalCertification` database and a test certificate.
3. Make sure the Windows account running the application can read `dbo.Certificates`. Update `appsettings.Development.json` if the local SQL Server connection differs.
4. From the project folder run:

   ```powershell
   dotnet run --project ShrineGlobalCertification.csproj
   ```

5. Open `http://localhost:5089/client-search.html` and search for `TEST-ISO9001-0001`.

## Production deployment

1. Create a private `appsettings.json` from `appsettings.example.json` and enter the production SQL connection details. `appsettings.json` is ignored by Git and must not be shared or committed.
2. Grant the application SQL login only `SELECT` access to the configured certificate table and allow the web host to reach SQL Server through its firewall.
3. Publish the application:

   ```powershell
   dotnet publish ShrineGlobalCertification.csproj -c Release -o publish
   ```

4. Deploy the contents of `publish` to an ASP.NET Core 10 host and restart the application.
5. Verify the public `client-search.html` page with a known certificate number.

The API uses an exact parameterized certificate-number lookup, limits requests, returns certificate fields only, and does not send database details to the browser. The production publish output contains `appsettings.json`; keep it private and restrict access to the published files.
