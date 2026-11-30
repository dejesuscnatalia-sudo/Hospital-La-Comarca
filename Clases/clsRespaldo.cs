using System.Data;
using Microsoft.Data.SqlClient;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>
    /// Respaldo completo, verificación y restauración de la base de datos desde la aplicación.
    /// IMPORTANTE: las rutas son del equipo donde corre SQL Server (no del cliente),
    /// y la cuenta del servicio de SQL Server debe tener permiso de escritura en esa carpeta.
    /// Para restaurar se requiere un usuario con rol sysadmin o dbcreator.
    /// </summary>
    internal class clsRespaldo
    {
        public string BaseDatos => clsConexion.NombreBaseDatos();
        public string Servidor => clsConexion.NombreServidor();

        /// <summary>Mensajes del servidor de la última operación (avance, páginas procesadas...).</summary>
        public List<string> Mensajes { get; } = new List<string>();

        /// <summary>Carpeta de respaldos predeterminada de la instancia (SQL Server 2019+). "" si no se puede leer.</summary>
        public string CarpetaPredeterminada()
        {
            try
            {
                clsConexion cn = new clsConexion(
                    "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(400)) AS RUTA");
                DataTable dt = cn.Consultar().Tables["Tabla"];
                return dt.Rows.Count > 0 ? clsUtilerias.Texto(dt.Rows[0]["RUTA"]) : "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>carpeta + LICORERIA_EL_MAGUEY_20261129_153000.bak (respeta / o \ según la carpeta).</summary>
        public string ArmarRutaArchivo(string carpeta)
        {
            carpeta = carpeta.Trim();
            char sep = carpeta.Contains('/') && !carpeta.Contains('\\') ? '/' : '\\';
            if (!carpeta.EndsWith(sep)) carpeta += sep;
            return $"{carpeta}{BaseDatos}_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
        }

        /// <summary>
        /// BACKUP DATABASE nombre TO DISK = 'ruta'  (respaldo completo).
        /// INIT: sobrescribe el archivo si existe; CHECKSUM: permite verificarlo después.
        /// </summary>
        public string RespaldoCompleto(string rutaArchivo)
        {
            clsConexion cn = new clsConexion(
                "BACKUP DATABASE @bd TO DISK = @ruta " +
                "WITH INIT, CHECKSUM, STATS = 10, NAME = @nombre, DESCRIPTION = @descripcion;")
            {
                CadenaConexion = clsConexion.CadenaMaster(),
                TiempoEspera = 0
            };
            cn.AgregarParametro("@bd", BaseDatos);
            cn.AgregarParametro("@ruta", rutaArchivo);
            cn.AgregarParametro("@nombre", $"{BaseDatos} - Respaldo completo");
            cn.AgregarParametro("@descripcion", $"Respaldo completo generado desde la aplicación el {DateTime.Now:dd/MM/yyyy HH:mm}");
            cn.Ejecutar();
            GuardarMensajes(cn);
            return "Respaldo completo creado en:\n" + rutaArchivo;
        }

        /// <summary>RESTORE VERIFYONLY: comprueba que el archivo se pueda leer y restaurar, sin restaurarlo.</summary>
        public string Verificar(string rutaArchivo)
        {
            clsConexion cn = new clsConexion("RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM;")
            {
                CadenaConexion = clsConexion.CadenaMaster(),
                TiempoEspera = 0
            };
            cn.AgregarParametro("@ruta", rutaArchivo);
            cn.Ejecutar();
            GuardarMensajes(cn);
            return "El respaldo es válido.";
        }

        /// <summary>RESTORE HEADERONLY: qué base de datos y de qué fecha contiene el archivo.</summary>
        public DataRow LeerEncabezado(string rutaArchivo)
        {
            clsConexion cn = new clsConexion("RESTORE HEADERONLY FROM DISK = @ruta;")
            {
                CadenaConexion = clsConexion.CadenaMaster(),
                TiempoEspera = 0
            };
            cn.AgregarParametro("@ruta", rutaArchivo);
            DataTable dt = cn.Consultar().Tables["Tabla"];
            if (dt.Rows.Count == 0) throw new Exception("El archivo no contiene respaldos.");
            return dt.Rows[dt.Rows.Count - 1]; // el último respaldo guardado en el archivo
        }

        /// <summary>
        /// RESTORE DATABASE nombre FROM DISK = 'ruta' WITH REPLACE.
        /// 1) Se conecta a master.  2) Pone la BD en SINGLE_USER (cierra conexiones abiertas).
        /// 3) Restaura.  4) La regresa a MULTI_USER, aunque la restauración falle.
        /// </summary>
        public string Restaurar(string rutaArchivo)
        {
            const string script = @"
DECLARE @sql NVARCHAR(400);
IF DB_ID(@bd) IS NOT NULL
BEGIN
    SET @sql = N'ALTER DATABASE ' + QUOTENAME(@bd) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE';
    EXEC (@sql);
END
BEGIN TRY
    RESTORE DATABASE @bd FROM DISK = @ruta WITH REPLACE, STATS = 10;
END TRY
BEGIN CATCH
    IF DB_ID(@bd) IS NOT NULL
    BEGIN
        SET @sql = N'ALTER DATABASE ' + QUOTENAME(@bd) + N' SET MULTI_USER';
        EXEC (@sql);
    END;
    THROW;
END CATCH
SET @sql = N'ALTER DATABASE ' + QUOTENAME(@bd) + N' SET MULTI_USER';
EXEC (@sql);";

            // Cierra las conexiones que la aplicación tiene guardadas en el pool
            SqlConnection.ClearAllPools();

            clsConexion cn = new clsConexion(script)
            {
                CadenaConexion = clsConexion.CadenaMaster(),
                TiempoEspera = 0
            };
            cn.AgregarParametro("@bd", BaseDatos);
            cn.AgregarParametro("@ruta", rutaArchivo);
            cn.Ejecutar();
            GuardarMensajes(cn);

            // Las conexiones viejas del pool quedaron cortadas por ROLLBACK IMMEDIATE
            SqlConnection.ClearAllPools();
            return "Base de datos restaurada desde:\n" + rutaArchivo;
        }

        /// <summary>Historial de respaldos de esta BD (msdb.dbo.backupset). Sirve como evidencia.</summary>
        public DataTable HistorialRespaldos()
        {
            clsConexion cn = new clsConexion(@"
SELECT TOP 100
       b.backup_finish_date AS FECHA,
       CASE b.type WHEN 'D' THEN 'Completo' WHEN 'I' THEN 'Diferencial'
                   WHEN 'L' THEN 'Registro de transacciones' ELSE b.type END AS TIPO,
       CAST(b.backup_size / 1048576.0 AS DECIMAL(10,2)) AS TAMANO_MB,
       m.physical_device_name AS ARCHIVO
FROM msdb.dbo.backupset b
INNER JOIN msdb.dbo.backupmediafamily m ON m.media_set_id = b.media_set_id
WHERE b.database_name = @bd
ORDER BY b.backup_finish_date DESC;")
            {
                CadenaConexion = clsConexion.CadenaMaster()
            };
            cn.AgregarParametro("@bd", BaseDatos);
            return cn.Consultar().Tables["Tabla"];
        }

        /// <summary>Historial de restauraciones de esta BD (msdb.dbo.restorehistory). Sirve como evidencia.</summary>
        public DataTable HistorialRestauraciones()
        {
            clsConexion cn = new clsConexion(@"
SELECT TOP 100
       r.restore_date AS FECHA,
       b.backup_finish_date AS FECHA_RESPALDO,
       r.user_name AS USUARIO,
       m.physical_device_name AS ARCHIVO
FROM msdb.dbo.restorehistory r
INNER JOIN msdb.dbo.backupset b         ON b.backup_set_id = r.backup_set_id
INNER JOIN msdb.dbo.backupmediafamily m ON m.media_set_id  = b.media_set_id
WHERE r.destination_database_name = @bd
ORDER BY r.restore_date DESC;")
            {
                CadenaConexion = clsConexion.CadenaMaster()
            };
            cn.AgregarParametro("@bd", BaseDatos);
            return cn.Consultar().Tables["Tabla"];
        }

        private void GuardarMensajes(clsConexion cn)
        {
            Mensajes.Clear();
            Mensajes.AddRange(cn.Mensajes);
        }
    }
}
