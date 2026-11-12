namespace sistema_reparacion_telefonos.Models
{
    public class BackupFileViewModel
    {
        public string Nombre { get; set; } = string.Empty;

        public DateTime FechaCreacionUtc { get; set; }

        public long TamanoBytes { get; set; }

        public string TamanoLegible =>
            TamanoBytes >= 1024 * 1024
                ? $"{TamanoBytes / 1024d / 1024d:N2} MB"
                : $"{TamanoBytes / 1024d:N2} KB";
    }
}
