/* =====================================================================
   LICORERÍA EL MAGUEY - 02. VISTAS
   ---------------------------------------------------------------------
   Requisito 4.7: mínimo tres vistas con JOIN, funciones, campos
   calculados y orientadas a consultas o reportes.
   Requiere 01_Funciones.sql.

     vw_resumen_ventas        Ticket por venta con subtotal, IVA y total
     vw_detalle_ventas        Renglones de cada venta con importe
     vw_inventario_productos  Existencias, valor del inventario y estado
     vw_ventas_por_empleado   Desempeño de ventas por empleado
     vw_clientes_frecuentes   Compras acumuladas y descuento aplicable
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

/* ---------------------------------------------------------------------
   1. Resumen de ventas (encabezado del ticket)
   JOIN: venta + cliente + empleado + formato de pago
   Funciones: fn_total_venta, fn_subtotal_sin_iva, fn_calcular_iva
   --------------------------------------------------------------------- */
CREATE OR ALTER VIEW dbo.vw_resumen_ventas
AS
SELECT
    V.iID_VENTA                                                    AS FOLIO,
    V.dtFECHA_VENT                                                 AS FECHA,
    C.vNOMBRE + ISNULL(' ' + C.vAPELLIDO_P, '')
              + ISNULL(' ' + C.vAPELLIDO_M, '')                    AS CLIENTE,
    E.vNOMBRE + ' ' + E.vAP_PAT                                    AS EMPLEADO,
    F.vNOMBRE_FORMATO                                              AS FORMA_PAGO,
    ISNULL(D.ARTICULOS, 0)                                         AS ARTICULOS,
    dbo.fn_subtotal_sin_iva(dbo.fn_total_venta(V.iID_VENTA))       AS SUBTOTAL,
    dbo.fn_calcular_iva(dbo.fn_total_venta(V.iID_VENTA))           AS IVA,
    dbo.fn_total_venta(V.iID_VENTA)                                AS TOTAL
FROM dbo.TBL_VENTA V
INNER JOIN dbo.TBL_CLIENTE      C ON C.iID_CLIENTE      = V.iID_CLIENTE
INNER JOIN dbo.TBL_EMPLEADO     E ON E.iID_EMPLEADO     = V.iID_EMPLEADO
INNER JOIN dbo.TBL_FORMATO_PAGO F ON F.iID_FORMATO_PAGO = V.iID_FORMATO_PAGO
LEFT  JOIN (SELECT iID_VENTA, SUM(siCANT_VENTA) AS ARTICULOS
            FROM dbo.TBL_VENTA_DETALLE
            GROUP BY iID_VENTA) D ON D.iID_VENTA = V.iID_VENTA;
GO

/* ---------------------------------------------------------------------
   2. Detalle de ventas (renglones del ticket)
   JOIN: detalle + venta + producto + marca + tipo
   Campo calculado: IMPORTE = cantidad * precio
   --------------------------------------------------------------------- */
CREATE OR ALTER VIEW dbo.vw_detalle_ventas
AS
SELECT
    D.iID_VENTA                                                AS FOLIO,
    V.dtFECHA_VENT                                             AS FECHA,
    P.vNAME_BOTELLA                                            AS PRODUCTO,
    M.vNOMBRE_MARCA                                            AS MARCA,
    T.vNAME_TYPE                                               AS TIPO,
    P.iPRESENTACION_ML                                         AS PRESENTACION_ML,
    D.siCANT_VENTA                                             AS CANTIDAD,
    D.dPRECIO_VENTA                                            AS PRECIO_UNITARIO,
    CAST(D.siCANT_VENTA * D.dPRECIO_VENTA AS DECIMAL(14,2))    AS IMPORTE
FROM dbo.TBL_VENTA_DETALLE D
INNER JOIN dbo.TBL_VENTA           V ON V.iID_VENTA    = D.iID_VENTA
INNER JOIN dbo.TBL_PRODUCTOS       P ON P.iID_PRODUCTO = D.iID_PRODUCTO
INNER JOIN dbo.TBL_MARCA           M ON M.iID_MARCA    = P.iID_MARCA
INNER JOIN dbo.TBL_TIPOS_ALCOHOLES T ON T.iID_TYPE     = P.iID_TYPE;
GO

/* ---------------------------------------------------------------------
   3. Inventario de productos
   JOIN: producto + tipo + clasificación + marca + proveedor
   Función: fn_estado_stock
   Campos calculados: VALOR_INVENTARIO, ESTATUS
   --------------------------------------------------------------------- */
CREATE OR ALTER VIEW dbo.vw_inventario_productos
AS
SELECT
    P.iID_PRODUCTO                                        AS ID,
    P.vNAME_BOTELLA                                       AS PRODUCTO,
    M.vNOMBRE_MARCA                                       AS MARCA,
    T.vNAME_TYPE                                          AS TIPO,
    C.vNAME_CLASIFICATION                                 AS CLASIFICACION,
    PR.vNAME_EMPRESA                                      AS PROVEEDOR,
    P.iPRESENTACION_ML                                    AS PRESENTACION_ML,
    P.dGRADO_ALCOHOL                                      AS GRADO_ALCOHOL,
    P.iPRECIO_ACTUAL                                      AS PRECIO,
    P.iSTOCK                                              AS EXISTENCIAS,
    dbo.fn_estado_stock(P.iSTOCK)                         AS ESTADO_STOCK,
    CAST(P.iSTOCK * P.iPRECIO_ACTUAL AS DECIMAL(14,2))    AS VALOR_INVENTARIO,
    CASE P.bESTADO WHEN 1 THEN 'ACTIVO' ELSE 'BAJA' END   AS ESTATUS
FROM dbo.TBL_PRODUCTOS P
INNER JOIN dbo.TBL_TIPOS_ALCOHOLES         T  ON T.iID_TYPE           = P.iID_TYPE
INNER JOIN dbo.TBL_CLASIFICACION_ALCOHOLES C  ON C.iID_CLASIFICATION  = T.iID_CLASIFICATION
INNER JOIN dbo.TBL_MARCA                   M  ON M.iID_MARCA          = P.iID_MARCA
INNER JOIN dbo.TBL_PROVEEDOR               PR ON PR.iID_PROVEEDOR     = M.iID_PROVEEDOR;
GO

/* ---------------------------------------------------------------------
   4. Ventas por empleado (reporte de desempeño)
   JOIN: empleado + puesto + ventas (LEFT JOIN para incluir a quien no ha vendido)
   Campos calculados / agregados: NUM_VENTAS, TOTAL_VENDIDO, TICKET_PROMEDIO
   --------------------------------------------------------------------- */
CREATE OR ALTER VIEW dbo.vw_ventas_por_empleado
AS
SELECT
    E.iID_EMPLEADO                                        AS ID,
    E.vNOMBRE + ' ' + E.vAP_PAT + ISNULL(' ' + E.vAP_MAT, '') AS EMPLEADO,
    P.vNOMBRE_PUESTO                                      AS PUESTO,
    COUNT(V.iID_VENTA)                                    AS NUM_VENTAS,
    CAST(ISNULL(SUM(V.dTOTAL), 0) AS DECIMAL(14,2))       AS TOTAL_VENDIDO,
    CAST(ISNULL(AVG(V.dTOTAL), 0) AS DECIMAL(14,2))       AS TICKET_PROMEDIO,
    MAX(V.dtFECHA_VENT)                                   AS ULTIMA_VENTA
FROM dbo.TBL_EMPLEADO E
INNER JOIN dbo.TBL_PUESTOS_TRABAJO P ON P.iID_PUESTO   = E.iID_PUESTO
LEFT  JOIN dbo.TBL_VENTA           V ON V.iID_EMPLEADO = E.iID_EMPLEADO
WHERE E.bESTADO = 1
GROUP BY E.iID_EMPLEADO, E.vNOMBRE, E.vAP_PAT, E.vAP_MAT, P.vNOMBRE_PUESTO;
GO

/* ---------------------------------------------------------------------
   5. Clientes frecuentes
   JOIN: cliente + ventas
   Funciones: fn_edad, fn_porcentaje_descuento
   --------------------------------------------------------------------- */
CREATE OR ALTER VIEW dbo.vw_clientes_frecuentes
AS
SELECT
    C.iID_CLIENTE                                         AS ID,
    C.vNOMBRE + ISNULL(' ' + C.vAPELLIDO_P, '')
              + ISNULL(' ' + C.vAPELLIDO_M, '')           AS CLIENTE,
    C.cRFC                                                AS RFC,
    dbo.fn_edad(C.daFECHA_NAC)                            AS EDAD,
    COUNT(V.iID_VENTA)                                    AS NUM_COMPRAS,
    CAST(ISNULL(SUM(V.dTOTAL), 0) AS DECIMAL(14,2))       AS TOTAL_ACUMULADO,
    dbo.fn_porcentaje_descuento(C.iID_CLIENTE)            AS DESCUENTO_PORC,
    MAX(V.dtFECHA_VENT)                                   AS ULTIMA_COMPRA
FROM dbo.TBL_CLIENTE C
LEFT JOIN dbo.TBL_VENTA V ON V.iID_CLIENTE = C.iID_CLIENTE
WHERE C.bESTADO = 1
GROUP BY C.iID_CLIENTE, C.vNOMBRE, C.vAPELLIDO_P, C.vAPELLIDO_M, C.cRFC, C.daFECHA_NAC;
GO

/* Comprobación rápida */
SELECT name AS VISTA, create_date AS CREADA
FROM sys.views
WHERE name LIKE 'vw[_]%'
ORDER BY name;
GO
