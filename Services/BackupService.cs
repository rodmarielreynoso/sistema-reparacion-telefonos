using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Services
{
    public class BackupService
    {
        private static readonly Regex BackupNamePattern =
            new(@"^Backup_\d{8}_\d{9}\.bak$", RegexOptions.Compiled);

        private readonly string _connectionString;
        private readonly string _backupDirectory;

        public BackupService(
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "No está configurada la conexión de base de datos.");
            _backupDirectory = Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "Backups");
        }

        public Task<List<BackupFileViewModel>> ListarAsync()
        {
            Directory.CreateDirectory(_backupDirectory);
            var files = Directory.EnumerateFiles(_backupDirectory, "Backup_*.bak")
                .Select(path => new FileInfo(path))
                .Where(file => BackupNamePattern.IsMatch(file.Name))
                .OrderByDescending(file => file.CreationTimeUtc)
                .Select(file => new BackupFileViewModel
                {
                    Nombre = file.Name,
                    FechaCreacionUtc = file.CreationTimeUtc,
                    TamanoBytes = file.Length
                })
                .ToList();

            return Task.FromResult(files);
        }

        public async Task<string> CrearAsync(CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(_backupDirectory);
            var nombre = $"Backup_{DateTime.UtcNow:yyyyMMdd_HHmmssfff}.bak";
            var ruta = ObtenerRutaValidada(nombre);

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            var database = QuoteIdentifier(connection.Database);
            var rutaSql = ruta.Replace("'", "''", StringComparison.Ordinal);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 0;
            command.CommandText =
                $"BACKUP DATABASE {database} TO DISK = N'{rutaSql}' WITH COPY_ONLY, INIT, CHECKSUM;";
            await command.ExecuteNonQueryAsync(cancellationToken);

            await VerificarAsync(nombre, cancellationToken);
            return nombre;
        }

        public async Task VerificarAsync(
            string nombre,
            CancellationToken cancellationToken = default)
        {
            var ruta = ObtenerRutaValidada(nombre);
            if (!File.Exists(ruta))
            {
                throw new FileNotFoundException("No se encontró el archivo de respaldo.");
            }

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            var rutaSql = ruta.Replace("'", "''", StringComparison.Ordinal);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 0;
            command.CommandText = $"RESTORE VERIFYONLY FROM DISK = N'{rutaSql}' WITH CHECKSUM;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public string ObtenerRutaDescargable(string nombre) =>
            ObtenerRutaValidada(nombre);

        private string ObtenerRutaValidada(string nombre)
        {
            if (!BackupNamePattern.IsMatch(nombre))
            {
                throw new ArgumentException("El nombre del respaldo no es válido.", nameof(nombre));
            }

            var ruta = Path.GetFullPath(Path.Combine(_backupDirectory, nombre));
            var directorioCompleto = Path.GetFullPath(_backupDirectory) + Path.DirectorySeparatorChar;
            if (!ruta.StartsWith(directorioCompleto, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("La ruta del respaldo no es válida.", nameof(nombre));
            }

            return ruta;
        }

        private static string QuoteIdentifier(string identifier) =>
            $"[{identifier.Replace("]", "]]", StringComparison.Ordinal)}]";
    }
}
