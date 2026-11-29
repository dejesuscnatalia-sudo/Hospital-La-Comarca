namespace LicoreriaElMaguey.Clases
{
    internal static class clsGlobal
    {
        // Ajusta la cadena a tu servidor.
        // Windows (autenticación de Windows):
        public static string conexion =
            "Server=localhost;Database=LICORERIA_EL_MAGUEY;Integrated Security=True;TrustServerCertificate=True;";

        // Usuario de SQL Server (Linux/Mac, Docker o un usuario creado con DCL), por puerto 1433:
        // public static string conexion =
        //     "Server=localhost,1433;Database=LICORERIA_EL_MAGUEY;User Id=sa;Password=TuPassword;TrustServerCertificate=True;";
    }
}
