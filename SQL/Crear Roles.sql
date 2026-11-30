/* =====================================================================
   LICORERIA EL MAGUEY - USUARIOS, ROLES Y PERMISOS (DCL)
   ---------------------------------------------------------------------
   Perfiles:
     DBA (2)          -> sysadmin: control total del servidor
     Dueño            -> todo el sistema + respaldar (no restaurar)
     Jefe de cajeros  -> lo del cajero + eliminar ventas + baja/reactivar clientes
     Cajero           -> registrar ventas y clientes, consultar productos
   Ejecutar como sa, después de crear la base de datos.
   ===================================================================== */

/* =====================================================================
   1. LOGINS (nivel servidor)
   ===================================================================== */
USE master;
GO

-- ---------- Administradores de base de datos (equipo) ----------
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'dba_liz')
    CREATE LOGIN dba_liz WITH PASSWORD = 'Cambia_Esta-DBA1#01', CHECK_POLICY = ON;

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'dba_companero')
    CREATE LOGIN dba_companero WITH PASSWORD = 'Cambia_Esta-DBA2#01', CHECK_POLICY = ON;

ALTER SERVER ROLE sysadmin ADD MEMBER dba_liz;
ALTER SERVER ROLE sysadmin ADD MEMBER dba_companero;

-- ---------- Usuarios de la aplicación ----------
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'dueno_maguey')
    CREATE LOGIN dueno_maguey WITH PASSWORD = 'Cambia_Esta-Dueno#01', CHECK_POLICY = ON;

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'jefecajeros_maguey')
    CREATE LOGIN jefecajeros_maguey WITH PASSWORD = 'Cambia_Esta-JefeCaj#01', CHECK_POLICY = ON;

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'cajero1_maguey')
    CREATE LOGIN cajero1_maguey WITH PASSWORD = 'Cambia_Esta-Cajero1#01', CHECK_POLICY = ON;
GO

/* =====================================================================
   2. HISTORIAL DE RESPALDOS (msdb) - lo usa el formulario de respaldo
   ===================================================================== */
USE msdb;
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'dueno_maguey')
    CREATE USER dueno_maguey FOR LOGIN dueno_maguey;

GRANT SELECT ON dbo.backupset         TO dueno_maguey;
GRANT SELECT ON dbo.backupmediafamily TO dueno_maguey;
GRANT SELECT ON dbo.restorehistory    TO dueno_maguey;
GO

/* =====================================================================
   3. ROLES Y USUARIOS (nivel base de datos)
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

-- ---------- Limpieza de la estructura anterior (segundo cajero) ----------
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'cajero2_maguey')
    DROP USER cajero2_maguey;
GO

-- ---------- Roles ----------
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'rol_dueno' AND type = 'R')
    CREATE ROLE rol_dueno;

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'rol_cajero' AND type = 'R')
    CREATE ROLE rol_cajero;

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'rol_jefe_cajeros' AND type = 'R')
    CREATE ROLE rol_jefe_cajeros;
GO

-- ---------- Usuarios ----------
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'dueno_maguey')
    CREATE USER dueno_maguey FOR LOGIN dueno_maguey;

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'jefecajeros_maguey')
    CREATE USER jefecajeros_maguey FOR LOGIN jefecajeros_maguey;

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'cajero1_maguey')
    CREATE USER cajero1_maguey FOR LOGIN cajero1_maguey;
GO
-- Los DBA no necesitan usuario aquí: como sysadmin entran a cualquier base como dbo.

-- ---------- Asignación de roles ----------
ALTER ROLE rol_dueno        ADD MEMBER dueno_maguey;
ALTER ROLE rol_jefe_cajeros ADD MEMBER jefecajeros_maguey;
ALTER ROLE rol_cajero       ADD MEMBER cajero1_maguey;

-- El jefe de cajeros HEREDA los permisos del cajero (rol dentro de rol)
ALTER ROLE rol_cajero ADD MEMBER rol_jefe_cajeros;
GO

/* =====================================================================
   4. PERMISOS
   ===================================================================== */

-- ---------- Dueño ----------
GRANT EXECUTE TO rol_dueno;     -- todos los procedimientos y funciones (incluye los que agreguen después)
GRANT SELECT  TO rol_dueno;     -- tablas y vistas (reportes)
GRANT EXECUTE ON TYPE::dbo.type_pedidos_detalle TO rol_dueno;
GRANT EXECUTE ON TYPE::dbo.type_venta_detalle   TO rol_dueno;
ALTER ROLE db_backupoperator ADD MEMBER dueno_maguey;   -- puede RESPALDAR (no restaurar)

-- ---------- Cajero (y por herencia, jefe de cajeros) ----------
GRANT EXECUTE ON dbo.sp_crud_ventas    TO rol_cajero;
GRANT EXECUTE ON dbo.sp_crud_cliente   TO rol_cajero;
GRANT EXECUTE ON dbo.sp_crud_productos TO rol_cajero;   -- consultar productos para vender
GRANT EXECUTE ON dbo.sp_crud_empleado  TO rol_cajero;   -- combo de empleado en ventas
GRANT EXECUTE ON dbo.sp_crud_form_pago TO rol_cajero;   -- combo de formato de pago
GRANT EXECUTE ON TYPE::dbo.type_venta_detalle TO rol_cajero;
GO

-- ---------- Jefe de cajeros ----------
-- No necesita GRANT propios: hereda los de rol_cajero.
-- Sus permisos extra (eliminar ventas, baja/reactivar clientes) se validan
-- dentro de sp_crud_ventas y sp_crud_cliente con IS_ROLEMEMBER('rol_jefe_cajeros').

/* =====================================================================
   5. LIMPIEZA DEL LOGIN ANTERIOR (segundo cajero)
   ===================================================================== */
USE master;
GO
IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'cajero2_maguey')
    DROP LOGIN cajero2_maguey;
GO

/* =====================================================================
   6. COMPROBACIÓN: quién pertenece a qué rol
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO
SELECT r.name AS ROL, m.name AS MIEMBRO
FROM sys.database_role_members rm
INNER JOIN sys.database_principals r ON r.principal_id = rm.role_principal_id
INNER JOIN sys.database_principals m ON m.principal_id = rm.member_principal_id
WHERE r.name IN ('rol_dueno', 'rol_jefe_cajeros', 'rol_cajero', 'db_backupoperator')
ORDER BY r.name, m.name;

SELECT name AS DBA
FROM sys.server_principals
WHERE IS_SRVROLEMEMBER('sysadmin', name) = 1 AND type = 'S';
GO