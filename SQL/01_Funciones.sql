/* =====================================================================
   LICORERÍA EL MAGUEY - 01. FUNCIONES DEFINIDAS POR EL USUARIO
   ---------------------------------------------------------------------
   Requisito 4.5: mínimo tres funciones que apoyen la lógica de negocio.
   Se ejecuta DESPUÉS de PRODUCTO_TERMINAL_corregido.sql.

   Funciones escalares
     fn_subtotal_sin_iva      Base gravable de un importe que ya incluye IVA
     fn_calcular_iva          IVA (16 %) contenido en un importe
     fn_total_venta           Total de una venta a partir de su detalle
     fn_estado_stock          Clasificación del nivel de existencias
     fn_edad                  Edad exacta en años a partir de una fecha
     fn_porcentaje_descuento  Descuento por lealtad según compras acumuladas
   Función con valor de tabla (estadística)
     fn_productos_mas_vendidos  Ranking de productos vendidos en un periodo
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

/* ---------------------------------------------------------------------
   1. Cálculo de impuestos
   En México los precios al público incluyen IVA (16 %).
   Subtotal = Total / 1.16      IVA = Total - Subtotal
   --------------------------------------------------------------------- */
CREATE OR ALTER FUNCTION dbo.fn_subtotal_sin_iva (@total DECIMAL(14,2))
RETURNS DECIMAL(14,2)
AS
BEGIN
    RETURN ROUND(ISNULL(@total, 0) / 1.16, 2);
END;
GO

CREATE OR ALTER FUNCTION dbo.fn_calcular_iva (@total DECIMAL(14,2))
RETURNS DECIMAL(14,2)
AS
BEGIN
    RETURN ISNULL(@total, 0) - dbo.fn_subtotal_sin_iva(@total);
END;
GO

/* ---------------------------------------------------------------------
   2. Cálculo de totales
   Suma cantidad * precio de todos los renglones de una venta.
   --------------------------------------------------------------------- */
CREATE OR ALTER FUNCTION dbo.fn_total_venta (@id_venta INT)
RETURNS DECIMAL(14,2)
AS
BEGIN
    DECLARE @total DECIMAL(14,2);

    SELECT @total = SUM(CAST(siCANT_VENTA AS DECIMAL(14,2)) * ISNULL(dPRECIO_VENTA, 0))
    FROM dbo.TBL_VENTA_DETALLE
    WHERE iID_VENTA = @id_venta;

    RETURN ISNULL(@total, 0);
END;
GO

/* ---------------------------------------------------------------------
   3. Estado del inventario
   0 piezas = AGOTADO | 1 a 5 = STOCK BAJO (punto de reorden) | > 5 = DISPONIBLE
   --------------------------------------------------------------------- */
CREATE OR ALTER FUNCTION dbo.fn_estado_stock (@stock INT)
RETURNS VARCHAR(12)
AS
BEGIN
    RETURN CASE
               WHEN @stock IS NULL OR @stock <= 0 THEN 'AGOTADO'
               WHEN @stock <= 5                   THEN 'STOCK BAJO'
               ELSE                                    'DISPONIBLE'
           END;
END;
GO

/* ---------------------------------------------------------------------
   4. Edad exacta (DATEDIFF(YEAR) sólo resta años; aquí se descuenta un año
      si todavía no llega el cumpleaños). Útil para validar mayoría de edad.
   --------------------------------------------------------------------- */
CREATE OR ALTER FUNCTION dbo.fn_edad (@fecha_nac DATE)
RETURNS INT
AS
BEGIN
    IF @fecha_nac IS NULL RETURN NULL;

    DECLARE @hoy DATE = CAST(GETDATE() AS DATE);
    RETURN DATEDIFF(YEAR, @fecha_nac, @hoy)
         - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, @fecha_nac, @hoy), @fecha_nac) > @hoy
                THEN 1 ELSE 0 END;
END;
GO

/* ---------------------------------------------------------------------
   5. Cálculo de descuentos (programa de lealtad)
   Compras acumuladas del cliente:
     >= $10,000 -> 10 %     >= $5,000 -> 5 %     menor -> 0 %
   --------------------------------------------------------------------- */
CREATE OR ALTER FUNCTION dbo.fn_porcentaje_descuento (@id_cliente INT)
RETURNS DECIMAL(5,2)
AS
BEGIN
    DECLARE @acumulado DECIMAL(14,2);

    SELECT @acumulado = SUM(ISNULL(dTOTAL, 0))
    FROM dbo.TBL_VENTA
    WHERE iID_CLIENTE = @id_cliente;

    RETURN CASE
               WHEN ISNULL(@acumulado, 0) >= 10000 THEN 10.00
               WHEN ISNULL(@acumulado, 0) >=  5000 THEN  5.00
               ELSE 0.00
           END;
END;
GO

/* ---------------------------------------------------------------------
   6. Obtención de estadísticas (función con valor de tabla, en línea)
   Productos más vendidos entre dos fechas (ambas inclusive).
   Uso: SELECT * FROM dbo.fn_productos_mas_vendidos('2026-11-01', '2026-11-30')
   --------------------------------------------------------------------- */
CREATE OR ALTER FUNCTION dbo.fn_productos_mas_vendidos (@inicio DATE, @fin DATE)
RETURNS TABLE
AS
RETURN
(
    SELECT
        P.iID_PRODUCTO,
        P.vNAME_BOTELLA                                         AS PRODUCTO,
        M.vNOMBRE_MARCA                                         AS MARCA,
        SUM(D.siCANT_VENTA)                                     AS PIEZAS_VENDIDAS,
        SUM(CAST(D.siCANT_VENTA AS DECIMAL(14,2)) * D.dPRECIO_VENTA) AS IMPORTE_VENDIDO,
        DENSE_RANK() OVER (ORDER BY SUM(D.siCANT_VENTA) DESC)   AS POSICION
    FROM dbo.TBL_VENTA_DETALLE D
    INNER JOIN dbo.TBL_VENTA     V ON V.iID_VENTA    = D.iID_VENTA
    INNER JOIN dbo.TBL_PRODUCTOS P ON P.iID_PRODUCTO = D.iID_PRODUCTO
    INNER JOIN dbo.TBL_MARCA     M ON M.iID_MARCA    = P.iID_MARCA
    WHERE V.dtFECHA_VENT >= @inicio
      AND V.dtFECHA_VENT <  DATEADD(DAY, 1, @fin)
    GROUP BY P.iID_PRODUCTO, P.vNAME_BOTELLA, M.vNOMBRE_MARCA
);
GO

/* Comprobación rápida */
SELECT name AS FUNCION, type_desc AS TIPO
FROM sys.objects
WHERE type IN ('FN', 'IF', 'TF') AND name LIKE 'fn[_]%'
ORDER BY name;
GO
