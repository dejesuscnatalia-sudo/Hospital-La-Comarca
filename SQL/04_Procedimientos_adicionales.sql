/* =====================================================================
   LICORERÍA EL MAGUEY - 04. PROCEDIMIENTOS ALMACENADOS ADICIONALES
   ---------------------------------------------------------------------
   Requisito 4.6: procedimientos almacenados; al menos uno con manejo de
   transacciones, COMMIT, ROLLBACK y control de errores.

   Los sp_crud_* del script principal ya cumplen el requisito. Este script
   agrega la lógica de negocio que estaba pendiente:

     sp_recibir_pedido         Recepción de mercancía: suma el pedido al
                               inventario en una transacción explícita.
     sp_crud_sueldos           Historial de sueldos (TBL_SUELDOS_HIST no
                               tenía procedimiento): cierra la vigencia
                               anterior y abre la nueva en una transacción.
     sp_reporte_ventas_periodo Reporte de ventas entre dos fechas (usa las
                               vistas y la función de estadísticas).

   Requiere 01_Funciones.sql, 02_Vistas.sql y 03_Triggers.sql.
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

/* =====================================================================
   1. RECEPCIÓN DE PEDIDO
   Pasos dentro de UNA transacción:
     a) valida que el pedido exista y no se haya recibido
     b) suma al stock las cantidades del detalle
     c) marca el pedido como recibido y registra la fecha de llegada
   Si cualquier paso falla -> ROLLBACK y el inventario queda intacto.
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_recibir_pedido
    @id_pedido      INT,
    @fecha_llegada  DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;     -- cualquier error de ejecución invalida la transacción

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @recibido BIT, @fecha_pedido DATETIME;

        SELECT @recibido     = bINVENTARIO_APLICADO,
               @fecha_pedido = dtFECHA_PEDIDO
        FROM dbo.TBL_PEDIDOS WITH (UPDLOCK, HOLDLOCK)
        WHERE iID_PEDIDO = @id_pedido;

        IF @recibido IS NULL
            RAISERROR ('El pedido %d no existe.', 16, 1, @id_pedido);

        IF @recibido = 1
            RAISERROR ('El pedido %d ya fue recibido anteriormente.', 16, 1, @id_pedido);

        IF NOT EXISTS (SELECT 1 FROM dbo.TBL_PEDIDOS_DETALLE WHERE iID_PEDIDO = @id_pedido)
            RAISERROR ('El pedido %d no tiene productos.', 16, 1, @id_pedido);

        SET @fecha_llegada = ISNULL(@fecha_llegada, GETDATE());
        IF @fecha_llegada < @fecha_pedido
            RAISERROR ('La fecha de llegada no puede ser anterior a la fecha del pedido.', 16, 1);

        -- b) Entrada al inventario
        UPDATE P
        SET P.iSTOCK = P.iSTOCK + X.CANTIDAD
        FROM dbo.TBL_PRODUCTOS P
        INNER JOIN (SELECT iID_PRODUCTO, SUM(iCANT_PEDIDO) AS CANTIDAD
                    FROM dbo.TBL_PEDIDOS_DETALLE
                    WHERE iID_PEDIDO = @id_pedido
                    GROUP BY iID_PRODUCTO) X ON X.iID_PRODUCTO = P.iID_PRODUCTO;

        -- c) Cierre del pedido
        UPDATE dbo.TBL_PEDIDOS
        SET dtFECHA_LLEGADAPED   = @fecha_llegada,
            bINVENTARIO_APLICADO = 1
        WHERE iID_PEDIDO = @id_pedido;

        COMMIT TRANSACTION;

        SELECT CONCAT('Pedido ', @id_pedido, ' recibido. Inventario actualizado.') AS MENSAJE;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;      -- se propaga el error original a la aplicación
    END CATCH;
END;
GO

/* =====================================================================
   2. HISTORIAL DE SUELDOS
   @opciones 1 = consultar historial (id_empleado 0 = todos)
             2 = registrar nuevo sueldo (cierra el vigente y abre otro)
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_crud_sueldos
    @opciones      INT           = 1,
    @id_empleado   INT           = 0,
    @monto         DECIMAL(10,2) = 0,
    @inicio        DATE          = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @opciones = 1
    BEGIN
        SELECT H.iID_HIST, H.iID_EMPLEADO,
               E.vNOMBRE + ' ' + E.vAP_PAT AS EMPLEADO,
               H.dMONTO, H.daINICIO_VIGENCIA, H.daFINAL_VIGENCIA,
               CASE WHEN H.daFINAL_VIGENCIA IS NULL THEN 'VIGENTE' ELSE 'HISTÓRICO' END AS SITUACION
        FROM dbo.TBL_SUELDOS_HIST H
        INNER JOIN dbo.TBL_EMPLEADO E ON E.iID_EMPLEADO = H.iID_EMPLEADO
        WHERE @id_empleado = 0 OR H.iID_EMPLEADO = @id_empleado
        ORDER BY H.iID_EMPLEADO, H.daINICIO_VIGENCIA DESC;
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @opciones <> 2
            RAISERROR ('Opción inválida.', 16, 1);

        IF NOT EXISTS (SELECT 1 FROM dbo.TBL_EMPLEADO WHERE iID_EMPLEADO = @id_empleado AND bESTADO = 1)
            RAISERROR ('El empleado no existe o está dado de baja.', 16, 1);

        IF @monto <= 0
            RAISERROR ('El sueldo debe ser mayor a cero.', 16, 1);

        SET @inicio = ISNULL(@inicio, CAST(GETDATE() AS DATE));

        DECLARE @inicio_vigente DATE =
            (SELECT daINICIO_VIGENCIA
             FROM dbo.TBL_SUELDOS_HIST WITH (UPDLOCK, HOLDLOCK)
             WHERE iID_EMPLEADO = @id_empleado AND daFINAL_VIGENCIA IS NULL);

        IF @inicio_vigente IS NOT NULL AND @inicio <= @inicio_vigente
            RAISERROR ('La nueva vigencia debe iniciar después de la vigencia actual.', 16, 1);

        -- Se cierra el sueldo vigente el día anterior al nuevo inicio
        UPDATE dbo.TBL_SUELDOS_HIST
        SET daFINAL_VIGENCIA = DATEADD(DAY, -1, @inicio)
        WHERE iID_EMPLEADO = @id_empleado AND daFINAL_VIGENCIA IS NULL;

        DECLARE @id_hist INT =
            (SELECT ISNULL(MAX(iID_HIST), 0) + 1 FROM dbo.TBL_SUELDOS_HIST WITH (UPDLOCK, HOLDLOCK));

        INSERT INTO dbo.TBL_SUELDOS_HIST (iID_HIST, iID_EMPLEADO, dMONTO, daINICIO_VIGENCIA, daFINAL_VIGENCIA)
        VALUES (@id_hist, @id_empleado, @monto, @inicio, NULL);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

/* =====================================================================
   3. REPORTE DE VENTAS POR PERIODO
   Devuelve tres conjuntos de resultados:
     1) Totales del periodo (ventas, subtotal, IVA, total)
     2) Ventas del periodo (vw_resumen_ventas)
     3) Productos más vendidos (fn_productos_mas_vendidos)
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_reporte_ventas_periodo
    @inicio DATE,
    @fin    DATE
AS
BEGIN
    SET NOCOUNT ON;

    IF @inicio IS NULL OR @fin IS NULL OR @fin < @inicio
    BEGIN
        RAISERROR ('Periodo inválido: la fecha final debe ser mayor o igual a la inicial.', 16, 1);
        RETURN;
    END;

    SELECT COUNT(*)                     AS NUM_VENTAS,
           ISNULL(SUM(ARTICULOS), 0)    AS ARTICULOS,
           ISNULL(SUM(SUBTOTAL), 0)     AS SUBTOTAL,
           ISNULL(SUM(IVA), 0)          AS IVA,
           ISNULL(SUM(TOTAL), 0)        AS TOTAL
    FROM dbo.vw_resumen_ventas
    WHERE FECHA >= @inicio AND FECHA < DATEADD(DAY, 1, @fin);

    SELECT *
    FROM dbo.vw_resumen_ventas
    WHERE FECHA >= @inicio AND FECHA < DATEADD(DAY, 1, @fin)
    ORDER BY FECHA;

    SELECT *
    FROM dbo.fn_productos_mas_vendidos(@inicio, @fin)
    ORDER BY POSICION, PRODUCTO;
END;
GO

/* Comprobación rápida */
SELECT name AS PROCEDIMIENTO, modify_date AS MODIFICADO
FROM sys.procedures
ORDER BY name;
GO
