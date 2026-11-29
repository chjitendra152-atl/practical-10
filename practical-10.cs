using Microsoft.Data.SqlClient;

namespace StudentManagementAPI.Data
{
    public static class DatabaseInitializer
    {
        private static string? _workingConnectionString;

        public static string? WorkingConnectionString =>
            _workingConnectionString;

        public static async Task InitializeAsync(
            IConfiguration configuration,
            ILogger logger)
        {
            string connectionString =
                configuration.GetConnectionString("DefaultConnection")
                ?? @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=StudentAPI;Integrated Security=True;TrustServerCertificate=True";

            try
            {
                var builder =
                    new SqlConnectionStringBuilder(connectionString);

                string databaseName = builder.InitialCatalog;

                builder.InitialCatalog = "master";

                using (var con = new SqlConnection(builder.ConnectionString))
                {
                    await con.OpenAsync();

                    string query = @"
                        IF DB_ID(@DatabaseName) IS NULL
                        BEGIN
                            DECLARE @sql NVARCHAR(MAX);
                            SET @sql = N'CREATE DATABASE '
                                + QUOTENAME(@DatabaseName);
                            EXEC sp_executesql @sql;
                        END";

                    using var cmd = new SqlCommand(query, con);

                    cmd.Parameters.AddWithValue(
                        "@DatabaseName", databaseName);

                    await cmd.ExecuteNonQueryAsync();
                }

                builder.InitialCatalog = databaseName;

                using (var con = new SqlConnection(builder.ConnectionString))
                {
                    await con.OpenAsync();

                    string query = @"
                        IF OBJECT_ID('Students', 'U') IS NULL
                        BEGIN
                            CREATE TABLE Students
                            (
                                Id INT IDENTITY(1,1) PRIMARY KEY,
                                Name NVARCHAR(100) NOT NULL,
                                Email NVARCHAR(100) NOT NULL,
                                Course NVARCHAR(100) NOT NULL
                            );

                            INSERT INTO Students
                            (Name, Email, Course)
                            VALUES
                            ('Alice Johnson',
                             'alice.johnson@example.com',
                             'Computer Science'),

                            ('Bob Smith',
                             'bob.smith@example.com',
                             'Information Technology'),

                            ('Charlie Brown',
                             'charlie.brown@example.com',
                             'Data Science');
                        END";

                    using var cmd = new SqlCommand(query, con);

                    await cmd.ExecuteNonQueryAsync();
                }

                _workingConnectionString =
                    builder.ConnectionString;

                logger.LogInformation("Database initialized successfully.");
            }
            catch (Exception ex)
            {
                _workingConnectionString = null;

                logger.LogWarning(
                    ex,
                    "Database unavailable. Using in-memory data.");
            }
        }
    }
}