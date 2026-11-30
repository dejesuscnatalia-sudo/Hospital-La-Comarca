using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace LicoreriaElMaguey.Clases
{
    /// La cadena de conexión se arma con conexion.json (que está en .gitignore).
    /// Orden: 1) variable de entorno LICORERIA_CONEXION  2) conexion.json junto al ejecutable.
    internal static class clsGlobal
    {
        private const string ARCHIVO = "conexion.json";
        private const string VARIABLE_ENTORNO = "LICORERIA_CONEXION";

        private static string _conexion;

        // Se lee una sola vez, la primera vez que se usa. El resto del proyecto no cambia.
        public static string conexion => _conexion ??= CargarConexion();

        private class DatosConexion
        {
            public string Servidor { get; set; } = "localhost";
            public string BaseDatos { get; set; } = "LICORERIA_EL_MAGUEY";
            public string Usuario { get; set; } = "";
            public string Password { get; set; } = "";
        }

        private static string CargarConexion()
        {
            string deEntorno = Environment.GetEnvironmentVariable(VARIABLE_ENTORNO);
            if (!string.IsNullOrWhiteSpace(deEntorno))
                return deEntorno;

            string ruta = Path.Combine(AppContext.BaseDirectory, ARCHIVO);
            if (!File.Exists(ruta))
                throw new Exception(
                    $"No se encontró el archivo {ARCHIVO}.\n\n" +
                    "Copia conexion.ejemplo.json como conexion.json en la carpeta del proyecto, " +
                    "escribe tus datos de conexión y vuelve a compilar.");

            DatosConexion datos = JsonSerializer.Deserialize<DatosConexion>(
                File.ReadAllText(ruta),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip });

            // SqlConnectionStringBuilder evita problemas si la contraseña trae ; o comillas
            SqlConnectionStringBuilder cadena = new SqlConnectionStringBuilder
            {
                DataSource = datos.Servidor,
                InitialCatalog = datos.BaseDatos,
                TrustServerCertificate = true,
                ConnectTimeout = 15
            };

            if (string.IsNullOrWhiteSpace(datos.Usuario))
                cadena.IntegratedSecurity = true;   // vacío = autenticación de Windows (servidor local)
            else
            {
                cadena.UserID = datos.Usuario;
                cadena.Password = datos.Password;
            }

            return cadena.ConnectionString;
        }
    }
}
