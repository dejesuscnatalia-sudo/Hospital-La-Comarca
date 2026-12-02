/* =====================================================================
   LICORERÍA EL MAGUEY - 08. RESPALDO Y RESTAURACIÓN (T-SQL de referencia)
   ---------------------------------------------------------------------
   La aplicación ejecuta estas mismas sentencias desde el formulario
   "Respaldo y restauración" (frmRespaldo / clsRespaldo), que es la vía
   oficial del requisito 4.9. Este script documenta el procedimiento y
   permite reproducir la prueba desde SSMS.

   Ajustar @carpeta a una ruta del equipo donde corre SQL Server con
   permiso de escritura para la cuenta del servicio.
   ===================================================================== */
USE master;
GO

/* ---------------- 1. RESPALDO COMPLETO ---------------- */
DECLARE @carpeta NVARCHAR(260) = N'C:\Respaldos\';
DECLARE @archivo NVARCHAR(400) =
    @carpeta + N'LICORERIA_EL_MAGUEY_' + FORMAT(GETDATE(), 'yyyyMMdd_HHmmss') + N'.bak';

BACKUP DATABASE LICORERIA_EL_MAGUEY
TO DISK = @archivo
WITH INIT, CHECKSUM, STATS = 10,
     NAME = N'LICORERIA_EL_MAGUEY - Respaldo completo';

PRINT N'Respaldo generado: ' + @archivo;

/* ---------------- 2. VERIFICACIÓN ---------------- */
RESTORE VERIFYONLY FROM DISK = @archivo WITH CHECKSUM;
RESTORE HEADERONLY FROM DISK = @archivo;
GO

/* ---------------- 3. PRUEBA: simular pérdida de información ---------------- */
USE LICORERIA_EL_MAGUEY;
GO
SELECT COUNT(*) AS CLIENTES_ANTES_DE_LA_PERDIDA FROM dbo.TBL_CLIENTE;
-- Se modifica un dato para comprobar después que la restauración lo recupera
UPDATE dbo.TBL_CLIENTE SET vNOMBRE = 'DATO ALTERADO' WHERE iID_CLIENTE = 2;
SELECT iID_CLIENTE, vNOMBRE FROM dbo.TBL_CLIENTE WHERE iID_CLIENTE = 2;
GO

/* ---------------- 4. RESTAURACIÓN ----------------
   Sustituir el nombre del archivo por el generado en el paso 1. */
USE master;
GO
ALTER DATABASE LICORERIA_EL_MAGUEY SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE LICORERIA_EL_MAGUEY
FROM DISK = N'C:\Respaldos\LICORERIA_EL_MAGUEY_aaaammdd_hhmmss.bak'
WITH REPLACE, STATS = 10;
ALTER DATABASE LICORERIA_EL_MAGUEY SET MULTI_USER;
GO

/* ---------------- 5. COMPROBACIÓN ---------------- */
USE LICORERIA_EL_MAGUEY;
GO
SELECT iID_CLIENTE, vNOMBRE AS NOMBRE_RECUPERADO FROM dbo.TBL_CLIENTE WHERE iID_CLIENTE = 2;

-- Historial (el mismo que muestra la aplicación)
SELECT TOP 10 b.backup_finish_date AS FECHA, b.type AS TIPO,
       CAST(b.backup_size / 1048576.0 AS DECIMAL(10,2)) AS TAMANO_MB,
       m.physical_device_name AS ARCHIVO
FROM msdb.dbo.backupset b
INNER JOIN msdb.dbo.backupmediafamily m ON m.media_set_id = b.media_set_id
WHERE b.database_name = 'LICORERIA_EL_MAGUEY'
ORDER BY b.backup_finish_date DESC;

SELECT TOP 10 r.restore_date AS FECHA_RESTAURACION, r.user_name AS USUARIO,
       b.backup_finish_date AS FECHA_RESPALDO
FROM msdb.dbo.restorehistory r
INNER JOIN msdb.dbo.backupset b ON b.backup_set_id = r.backup_set_id
WHERE r.destination_database_name = 'LICORERIA_EL_MAGUEY'
ORDER BY r.restore_date DESC;
GO
