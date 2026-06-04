using System;
using System.Data.SqlClient;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace PulperiaPOS.DataAccess
{
    public static class DBConnection
    {
        private const string ExpectedDatabaseName = "asociacionempleadosdb";
        private const string ForbiddenDatabaseName = "roblealtodb";
        private static readonly Lazy<string> connectionString = new(LoadConnectionString);

        public static SqlConnection GetConnection()
        {
            try
            {
                var connection = new SqlConnection(GetConnectionString());
                connection.Open();
                return connection;
            }
            catch (Exception ex)
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "db_log.txt");
                File.AppendAllText(logPath, $"[{DateTime.Now}] Error al abrir conexion: {ex.Message}{Environment.NewLine}");
                throw;
            }
        }

        public static string GetConnectionString() => connectionString.Value;

        public static bool TestConnection(out string databaseName, out string errorMessage)
        {
            databaseName = string.Empty;
            errorMessage = string.Empty;

            try
            {
                using var connection = GetConnection();
                using var command = new SqlCommand("SELECT DB_NAME();", connection);
                databaseName = command.ExecuteScalar()?.ToString() ?? string.Empty;

                if (!databaseName.Equals(ExpectedDatabaseName, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = $"La conexion abrio la base '{databaseName}', pero esta version debe usar '{ExpectedDatabaseName}'.";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        private static string LoadConnectionString()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();

            string? configuredConnectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(configuredConnectionString))
            {
                throw new InvalidOperationException("No se encontro ConnectionStrings:DefaultConnection en appsettings.json.");
            }

            ValidateConnectionString(configuredConnectionString);
            return configuredConnectionString;
        }

        private static void ValidateConnectionString(string configuredConnectionString)
        {
            if (configuredConnectionString.Contains(ForbiddenDatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("La conexion apunta a roblealtodb. Esta version debe usar asociacionempleadosdb.");
            }

            if (!configuredConnectionString.Contains(ExpectedDatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("La conexion no corresponde a esta version del sistema. Debe usar asociacionempleadosdb.");
            }
        }
    }
}
