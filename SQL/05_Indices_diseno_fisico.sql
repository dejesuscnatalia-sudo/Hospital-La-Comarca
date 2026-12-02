/* =====================================================================
   LICORERÍA EL MAGUEY - 05. ÍNDICES (DISEÑO FÍSICO)
   ---------------------------------------------------------------------
   SQL Server crea automáticamente un índice CLUSTERED por cada PRIMARY
   KEY y uno NONCLUSTERED por cada UNIQUE, pero NO indexa las columnas
   FOREIGN KEY. Los siguientes índices aceleran los JOIN de las vistas,
   la consulta del detalle en los maestro-detalle y los reportes por fecha.
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

-- Maestro-detalle de ventas
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VENTA_DETALLE_VENTA')
    CREATE NONCLUSTERED INDEX IX_VENTA_DETALLE_VENTA
        ON dbo.TBL_VENTA_DETALLE (iID_VENTA) INCLUDE (iID_PRODUCTO, siCANT_VENTA, dPRECIO_VENTA);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VENTA_DETALLE_PRODUCTO')
    CREATE NONCLUSTERED INDEX IX_VENTA_DETALLE_PRODUCTO
        ON dbo.TBL_VENTA_DETALLE (iID_PRODUCTO);

-- Reportes por fecha y por cliente / empleado
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VENTA_FECHA')
    CREATE NONCLUSTERED INDEX IX_VENTA_FECHA
        ON dbo.TBL_VENTA (dtFECHA_VENT) INCLUDE (iID_CLIENTE, iID_EMPLEADO, dTOTAL);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VENTA_CLIENTE')
    CREATE NONCLUSTERED INDEX IX_VENTA_CLIENTE  ON dbo.TBL_VENTA (iID_CLIENTE)  INCLUDE (dTOTAL);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_VENTA_EMPLEADO')
    CREATE NONCLUSTERED INDEX IX_VENTA_EMPLEADO ON dbo.TBL_VENTA (iID_EMPLEADO) INCLUDE (dTOTAL);

-- Maestro-detalle de pedidos
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PEDIDOS_DETALLE_PEDIDO')
    CREATE NONCLUSTERED INDEX IX_PEDIDOS_DETALLE_PEDIDO
        ON dbo.TBL_PEDIDOS_DETALLE (iID_PEDIDO) INCLUDE (iID_PRODUCTO, iCANT_PEDIDO, dCOSTO_COMPRA);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PEDIDOS_PROVEEDOR')
    CREATE NONCLUSTERED INDEX IX_PEDIDOS_PROVEEDOR ON dbo.TBL_PEDIDOS (iID_PROVEEDOR);

-- Catálogo de productos
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PRODUCTOS_MARCA')
    CREATE NONCLUSTERED INDEX IX_PRODUCTOS_MARCA ON dbo.TBL_PRODUCTOS (iID_MARCA);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PRODUCTOS_TIPO')
    CREATE NONCLUSTERED INDEX IX_PRODUCTOS_TIPO  ON dbo.TBL_PRODUCTOS (iID_TYPE);

-- Historial de sueldos
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SUELDOS_EMPLEADO')
    CREATE NONCLUSTERED INDEX IX_SUELDOS_EMPLEADO
        ON dbo.TBL_SUELDOS_HIST (iID_EMPLEADO, daINICIO_VIGENCIA);
GO

/* Archivos físicos de la base de datos (evidencia del diseño físico) */
SELECT name AS ARCHIVO_LOGICO, type_desc AS TIPO, physical_name AS RUTA_FISICA,
       CAST(size * 8 / 1024.0 AS DECIMAL(10,2)) AS TAMANO_MB, growth, is_percent_growth
FROM sys.database_files;

SELECT OBJECT_NAME(i.object_id) AS TABLA, i.name AS INDICE, i.type_desc AS TIPO,
       i.is_primary_key AS ES_PK, i.is_unique AS ES_UNICO, i.filter_definition AS FILTRO
FROM sys.indexes i
INNER JOIN sys.tables t ON t.object_id = i.object_id
WHERE i.name IS NOT NULL
ORDER BY TABLA, INDICE;
GO
