/* =====================================================================
   LICORERÍA EL MAGUEY - 03. TRIGGERS Y TABLAS DE AUDITORÍA
   ---------------------------------------------------------------------
   Requisito 4.8: mínimo dos triggers.

     trg_venta_detalle_inventario   Actualización automática de inventario
                                    (descuenta al vender, devuelve al cancelar)
                                    y validación de stock / producto activo.
     trg_productos_auditoria_precio Registro de auditoría de cambios de precio.
     trg_venta_auditoria_cancelacion Registro de auditoría de ventas eliminadas.
     trg_pedido_detalle_bloqueo     Validación automática: impide modificar el
                                    detalle de un pedido ya recibido en almacén.

   Notas técnicas
   - Los triggers trabajan por CONJUNTO (inserted / deleted), no por renglón,
     porque sp_crud_ventas inserta todo el detalle en una sola sentencia.
   - Si un trigger lanza THROW dentro de sp_crud_ventas, el CATCH del
     procedimiento hace ROLLBACK de TODA la venta (encabezado + detalle).
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

/* =====================================================================
   1. ESTRUCTURAS DE APOYO
   ===================================================================== */

-- Bitácora de cambios de precio
IF OBJECT_ID('dbo.TBL_AUDITORIA_PRECIOS', 'U') IS NULL
CREATE TABLE dbo.TBL_AUDITORIA_PRECIOS(
    iID_AUDITORIA     INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_AUDITORIA_PRECIOS PRIMARY KEY,
    iID_PRODUCTO      INT          NOT NULL
        CONSTRAINT FK_AUDPRECIO_PRODUCTO REFERENCES dbo.TBL_PRODUCTOS(iID_PRODUCTO),
    iPRECIO_ANTERIOR  INT          NOT NULL
        CONSTRAINT CK_AUDPRECIO_ANT CHECK (iPRECIO_ANTERIOR > 0),
    iPRECIO_NUEVO     INT          NOT NULL
        CONSTRAINT CK_AUDPRECIO_NVO CHECK (iPRECIO_NUEVO > 0),
    dtFECHA_CAMBIO    DATETIME     NOT NULL
        CONSTRAINT DF_AUDPRECIO_FECHA DEFAULT (GETDATE()),
    vUSUARIO          VARCHAR(128) NOT NULL
        CONSTRAINT DF_AUDPRECIO_USUARIO DEFAULT (SUSER_SNAME())
);
GO

-- Bitácora de ventas canceladas (eliminadas)
IF OBJECT_ID('dbo.TBL_AUDITORIA_VENTAS', 'U') IS NULL
CREATE TABLE dbo.TBL_AUDITORIA_VENTAS(
    iID_AUDITORIA     INT IDENTITY(1,1) NOT NULL
        CONSTRAINT PK_AUDITORIA_VENTAS PRIMARY KEY,
    iID_VENTA         INT           NOT NULL,          -- sin FK: la venta ya no existe
    dtFECHA_VENTA     DATETIME      NOT NULL,
    iID_CLIENTE       INT           NOT NULL,
    iID_EMPLEADO      INT           NOT NULL,
    dTOTAL            DECIMAL(14,2) NULL,
    dtFECHA_CANCELA   DATETIME      NOT NULL
        CONSTRAINT DF_AUDVENTA_FECHA DEFAULT (GETDATE()),
    vUSUARIO          VARCHAR(128)  NOT NULL
        CONSTRAINT DF_AUDVENTA_USUARIO DEFAULT (SUSER_SNAME())
);
GO

-- Bandera de pedido recibido (el inventario ya se sumó). Ver sp_recibir_pedido.
IF COL_LENGTH('dbo.TBL_PEDIDOS', 'bINVENTARIO_APLICADO') IS NULL
    ALTER TABLE dbo.TBL_PEDIDOS
        ADD bINVENTARIO_APLICADO BIT NOT NULL
            CONSTRAINT DF_PEDIDOS_INVENTARIO DEFAULT (0);
GO

/* =====================================================================
   2. TRIGGER DE INVENTARIO (ventas)
   AFTER INSERT, DELETE sobre TBL_VENTA_DETALLE
     DELETE -> regresa al stock lo que tenía el renglón eliminado
     INSERT -> valida producto activo y stock suficiente, y descuenta
   Al modificar una venta, sp_crud_ventas borra y vuelve a insertar el
   detalle: primero se devuelve el stock y después se descuenta el nuevo.
   ===================================================================== */
CREATE OR ALTER TRIGGER dbo.trg_venta_detalle_inventario
ON dbo.TBL_VENTA_DETALLE
AFTER INSERT, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- 1) Devolución de existencias por renglones eliminados
    IF EXISTS (SELECT 1 FROM deleted)
    BEGIN
        UPDATE P
        SET P.iSTOCK = P.iSTOCK + X.CANTIDAD
        FROM dbo.TBL_PRODUCTOS P
        INNER JOIN (SELECT iID_PRODUCTO, SUM(siCANT_VENTA) AS CANTIDAD
                    FROM deleted
                    GROUP BY iID_PRODUCTO) X ON X.iID_PRODUCTO = P.iID_PRODUCTO;
    END;

    IF NOT EXISTS (SELECT 1 FROM inserted)
        RETURN;

    -- 2) Validación: no se venden productos dados de baja
    IF EXISTS (SELECT 1
               FROM inserted I
               INNER JOIN dbo.TBL_PRODUCTOS P ON P.iID_PRODUCTO = I.iID_PRODUCTO
               WHERE P.bESTADO = 0)
    BEGIN
        ;THROW 50010, 'No se puede vender un producto dado de baja.', 1;
    END;

    -- 3) Validación: existencias suficientes
    DECLARE @producto VARCHAR(60), @disponible INT, @solicitado INT, @mensaje NVARCHAR(300);

    SELECT TOP (1)
           @producto   = P.vNAME_BOTELLA,
           @disponible = P.iSTOCK,
           @solicitado = X.CANTIDAD
    FROM dbo.TBL_PRODUCTOS P
    INNER JOIN (SELECT iID_PRODUCTO, SUM(siCANT_VENTA) AS CANTIDAD
                FROM inserted
                GROUP BY iID_PRODUCTO) X ON X.iID_PRODUCTO = P.iID_PRODUCTO
    WHERE P.iSTOCK < X.CANTIDAD;

    IF @producto IS NOT NULL
    BEGIN
        SET @mensaje = CONCAT(N'Stock insuficiente para "', @producto,
                              N'". Disponible: ', @disponible,
                              N', solicitado: ', @solicitado, N'.');
        THROW 50011, @mensaje, 1;
    END;

    -- 4) Descuento de existencias
    UPDATE P
    SET P.iSTOCK = P.iSTOCK - X.CANTIDAD
    FROM dbo.TBL_PRODUCTOS P
    INNER JOIN (SELECT iID_PRODUCTO, SUM(siCANT_VENTA) AS CANTIDAD
                FROM inserted
                GROUP BY iID_PRODUCTO) X ON X.iID_PRODUCTO = P.iID_PRODUCTO;
END;
GO

/* =====================================================================
   3. TRIGGER DE AUDITORÍA DE PRECIOS
   AFTER UPDATE sobre TBL_PRODUCTOS: guarda precio anterior y nuevo,
   fecha y usuario de SQL Server, sólo cuando el precio realmente cambió.
   (El trigger de inventario también actualiza TBL_PRODUCTOS, pero sólo
   la columna iSTOCK, por lo que aquí no genera registros.)
   ===================================================================== */
CREATE OR ALTER TRIGGER dbo.trg_productos_auditoria_precio
ON dbo.TBL_PRODUCTOS
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(iPRECIO_ACTUAL)
        RETURN;

    INSERT INTO dbo.TBL_AUDITORIA_PRECIOS (iID_PRODUCTO, iPRECIO_ANTERIOR, iPRECIO_NUEVO)
    SELECT I.iID_PRODUCTO, D.iPRECIO_ACTUAL, I.iPRECIO_ACTUAL
    FROM inserted I
    INNER JOIN deleted D ON D.iID_PRODUCTO = I.iID_PRODUCTO
    WHERE I.iPRECIO_ACTUAL <> D.iPRECIO_ACTUAL;
END;
GO

/* =====================================================================
   4. TRIGGER DE AUDITORÍA DE CANCELACIONES
   AFTER DELETE sobre TBL_VENTA: conserva evidencia de cada venta eliminada
   (sp_crud_ventas opción 3). El stock ya se devolvió en el trigger de
   detalle, porque el procedimiento elimina primero el detalle.
   ===================================================================== */
CREATE OR ALTER TRIGGER dbo.trg_venta_auditoria_cancelacion
ON dbo.TBL_VENTA
AFTER DELETE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TBL_AUDITORIA_VENTAS
           (iID_VENTA, dtFECHA_VENTA, iID_CLIENTE, iID_EMPLEADO, dTOTAL)
    SELECT iID_VENTA, dtFECHA_VENT, iID_CLIENTE, iID_EMPLEADO, dTOTAL
    FROM deleted;
END;
GO

/* =====================================================================
   5. TRIGGER DE VALIDACIÓN DE PEDIDOS RECIBIDOS
   Una vez que un pedido entró al inventario (bINVENTARIO_APLICADO = 1)
   su detalle ya no puede alterarse; de lo contrario el stock quedaría
   descuadrado respecto a lo recibido.
   ===================================================================== */
CREATE OR ALTER TRIGGER dbo.trg_pedido_detalle_bloqueo
ON dbo.TBL_PEDIDOS_DETALLE
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1
               FROM (SELECT iID_PEDIDO FROM inserted
                     UNION
                     SELECT iID_PEDIDO FROM deleted) X
               INNER JOIN dbo.TBL_PEDIDOS P ON P.iID_PEDIDO = X.iID_PEDIDO
               WHERE P.bINVENTARIO_APLICADO = 1)
    BEGIN
        ;THROW 50020, 'El pedido ya fue recibido en almacén; su detalle no puede modificarse ni eliminarse.', 1;
    END;
END;
GO

/* Comprobación rápida */
SELECT T.name AS TRIGGER_NOMBRE, OBJECT_NAME(T.parent_id) AS TABLA,
       CASE T.is_disabled WHEN 0 THEN 'HABILITADO' ELSE 'DESHABILITADO' END AS ESTADO
FROM sys.triggers T
WHERE T.parent_class = 1
ORDER BY TABLA, TRIGGER_NOMBRE;
GO
