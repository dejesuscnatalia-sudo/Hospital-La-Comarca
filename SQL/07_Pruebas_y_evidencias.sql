/* =====================================================================
   LICORERÍA EL MAGUEY - 07. PRUEBAS DE FUNCIONAMIENTO Y EVIDENCIAS
   ---------------------------------------------------------------------
   Ejecutar por secciones en SSMS (seleccionar el bloque y F5) después
   de 06_Datos_prueba.sql, y tomar captura de la pestaña "Resultados"
   y de la pestaña "Mensajes" de cada sección para el documento técnico.
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

/* =====================================================================
   SECCIÓN A. RESTRICCIONES (CONSTRAINTS)
   Cada intento inválido se ejecuta dentro de TRY/CATCH y se imprime el
   mensaje del motor, lo que demuestra que la restricción está activa.
   ===================================================================== */
PRINT '--- A1. PRIMARY KEY: insertar un formato de pago con ID repetido';
BEGIN TRY
    INSERT INTO dbo.TBL_FORMATO_PAGO (iID_FORMATO_PAGO, vNOMBRE_FORMATO) VALUES (1, 'Vales');
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;

PRINT '--- A2. FOREIGN KEY: tipo de alcohol con una clasificación inexistente';
BEGIN TRY
    INSERT INTO dbo.TBL_TIPOS_ALCOHOLES (iID_TYPE, vNAME_TYPE, iID_CLASIFICATION) VALUES (99, 'Ginebra', 99);
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;

PRINT '--- A3. UNIQUE: marca con nombre repetido';
BEGIN TRY
    INSERT INTO dbo.TBL_MARCA (iID_MARCA, vNOMBRE_MARCA, iID_PROVEEDOR) VALUES (99, 'Absolut', 1);
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;

PRINT '--- A4. NOT NULL: puesto sin nombre';
BEGIN TRY
    INSERT INTO dbo.TBL_PUESTOS_TRABAJO (iID_PUESTO, vNOMBRE_PUESTO) VALUES (99, NULL);
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;

PRINT '--- A5. CHECK: grado de alcohol mayor a 100 y cliente menor de edad';
BEGIN TRY
    UPDATE dbo.TBL_PRODUCTOS SET dGRADO_ALCOHOL = 120 WHERE iID_PRODUCTO = 1;
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;
BEGIN TRY
    INSERT INTO dbo.TBL_CLIENTE (iID_CLIENTE, vNOMBRE, cRFC, daFECHA_NAC)
    VALUES (99, 'Menor', 'MENO100101AA1', DATEADD(YEAR, -15, GETDATE()));
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;

PRINT '--- A6. DEFAULT: alta de cliente sin fecha de registro ni estado (se revierte al final)';
BEGIN TRANSACTION;
    INSERT INTO dbo.TBL_CLIENTE (iID_CLIENTE, vNOMBRE, cRFC, daFECHA_NAC)
    VALUES (98, 'Cliente Default', 'CDEF900101AA1', '1990-01-01');
    SELECT iID_CLIENTE, vNOMBRE, dtFECHA_REGISTRO AS [DEFAULT GETDATE()], bESTADO AS [DEFAULT 1]
    FROM dbo.TBL_CLIENTE WHERE iID_CLIENTE = 98;
ROLLBACK TRANSACTION;
GO

/* =====================================================================
   SECCIÓN B. FUNCIONES
   ===================================================================== */
SELECT dbo.fn_subtotal_sin_iva(1160.00)  AS SUBTOTAL_DE_1160,      -- 1000.00
       dbo.fn_calcular_iva(1160.00)      AS IVA_DE_1160,           --  160.00
       dbo.fn_total_venta(3)             AS TOTAL_VENTA_3,         -- 4583.00
       dbo.fn_estado_stock(0)            AS STOCK_0,
       dbo.fn_estado_stock(3)            AS STOCK_3,
       dbo.fn_estado_stock(20)           AS STOCK_20,
       dbo.fn_edad('2000-01-01')         AS EDAD_NACIDO_2000,
       dbo.fn_porcentaje_descuento(3)    AS DESCUENTO_CLIENTE_3,   -- 5.00 (acumula 6,900)
       dbo.fn_porcentaje_descuento(4)    AS DESCUENTO_CLIENTE_4;   -- 0.00

SELECT * FROM dbo.fn_productos_mas_vendidos('2026-11-01', '2026-11-30') ORDER BY POSICION;
GO

/* =====================================================================
   SECCIÓN C. VISTAS
   ===================================================================== */
SELECT * FROM dbo.vw_resumen_ventas       ORDER BY FOLIO;
SELECT * FROM dbo.vw_detalle_ventas       ORDER BY FOLIO, PRODUCTO;
SELECT * FROM dbo.vw_inventario_productos ORDER BY ESTADO_STOCK, PRODUCTO;
SELECT * FROM dbo.vw_ventas_por_empleado  ORDER BY TOTAL_VENDIDO DESC;
SELECT * FROM dbo.vw_clientes_frecuentes  ORDER BY TOTAL_ACUMULADO DESC;
GO

/* =====================================================================
   SECCIÓN D. PROCEDIMIENTOS ALMACENADOS Y TRANSACCIONES
   ===================================================================== */
PRINT '--- D1. Recepción del pedido 2 (COMMIT): el stock del producto 5 sube 6 piezas';
SELECT iID_PRODUCTO, vNAME_BOTELLA, iSTOCK AS STOCK_ANTES FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 5;
EXEC dbo.sp_recibir_pedido @id_pedido = 2;
SELECT iID_PRODUCTO, vNAME_BOTELLA, iSTOCK AS STOCK_DESPUES FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 5;
GO

PRINT '--- D2. Recibir de nuevo el pedido 2 (ROLLBACK): debe fallar y el stock no cambia';
BEGIN TRY
    EXEC dbo.sp_recibir_pedido @id_pedido = 2;
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ' en ', ERROR_PROCEDURE(), ': ', ERROR_MESSAGE());
END CATCH;
SELECT iID_PRODUCTO, iSTOCK AS STOCK_SIN_CAMBIO FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 5;
SELECT @@TRANCOUNT AS TRANSACCIONES_ABIERTAS;   -- 0: el ROLLBACK cerró la transacción
GO

PRINT '--- D3. Sueldo con vigencia anterior a la actual (ROLLBACK): el historial no cambia';
BEGIN TRY
    EXEC dbo.sp_crud_sueldos @opciones = 2, @id_empleado = 3, @monto = 11000, @inicio = '2026-03-01';
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;
EXEC dbo.sp_crud_sueldos @opciones = 1, @id_empleado = 3;
GO

PRINT '--- D4. Reporte de ventas de noviembre 2026 (3 conjuntos de resultados)';
EXEC dbo.sp_reporte_ventas_periodo @inicio = '2026-11-01', @fin = '2026-11-30';
GO

/* =====================================================================
   SECCIÓN E. TRIGGERS
   ===================================================================== */
PRINT '--- E1. Inventario: venta de 3 piezas del producto 6';
SELECT iID_PRODUCTO, vNAME_BOTELLA, iSTOCK AS STOCK_ANTES FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 6;

DECLARE @dv dbo.type_venta_detalle;
INSERT INTO @dv VALUES (NULL, 6, 3);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @id_empleado = 3,
     @id_formato_pago = 1, @id_cliente = 1, @detalle = @dv;

SELECT iID_PRODUCTO, vNAME_BOTELLA, iSTOCK AS STOCK_DESPUES FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 6;
SELECT TOP (1) * FROM dbo.vw_resumen_ventas ORDER BY FOLIO DESC;
GO

PRINT '--- E2. Validación de stock: vender 999 piezas del producto 10 (la venta completa se revierte)';
DECLARE @folio_antes INT = (SELECT MAX(iID_VENTA) FROM dbo.TBL_VENTA);
DECLARE @dv dbo.type_venta_detalle;
INSERT INTO @dv VALUES (NULL, 10, 999);
BEGIN TRY
    EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @id_empleado = 3,
         @id_formato_pago = 1, @id_cliente = 1, @detalle = @dv;
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;
SELECT @folio_antes AS ULTIMO_FOLIO_ANTES, MAX(iID_VENTA) AS ULTIMO_FOLIO_DESPUES FROM dbo.TBL_VENTA;
SELECT iID_PRODUCTO, vNAME_BOTELLA, iSTOCK AS STOCK_SIN_CAMBIO FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 10;
GO

PRINT '--- E3. Cancelación: se elimina la venta de E1, el stock regresa y queda en la auditoría';
DECLARE @ultima INT = (SELECT MAX(iID_VENTA) FROM dbo.TBL_VENTA);
EXEC dbo.sp_crud_ventas @opciones = 3, @id_venta = @ultima;
SELECT iID_PRODUCTO, vNAME_BOTELLA, iSTOCK AS STOCK_RESTITUIDO FROM dbo.TBL_PRODUCTOS WHERE iID_PRODUCTO = 6;
SELECT * FROM dbo.TBL_AUDITORIA_VENTAS ORDER BY iID_AUDITORIA DESC;
GO

PRINT '--- E4. Auditoría de precios: el producto 1 cambia de 389 a 399';
UPDATE dbo.TBL_PRODUCTOS SET iPRECIO_ACTUAL = 399 WHERE iID_PRODUCTO = 1;
SELECT A.*, P.vNAME_BOTELLA
FROM dbo.TBL_AUDITORIA_PRECIOS A
INNER JOIN dbo.TBL_PRODUCTOS P ON P.iID_PRODUCTO = A.iID_PRODUCTO
ORDER BY A.iID_AUDITORIA DESC;
GO

PRINT '--- E5. Bloqueo de pedido recibido: intentar eliminar el pedido 1';
BEGIN TRY
    EXEC dbo.sp_crud_pedidos @opciones = 3, @id_pedido = 1;
END TRY
BEGIN CATCH
    PRINT CONCAT('Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH;
SELECT iID_PEDIDO, dtFECHA_LLEGADAPED, bINVENTARIO_APLICADO FROM dbo.TBL_PEDIDOS;
GO

/* =====================================================================
   SECCIÓN F. INVENTARIO DE OBJETOS (evidencia general)
   ===================================================================== */
SELECT type_desc AS TIPO_OBJETO, COUNT(*) AS CANTIDAD
FROM sys.objects
WHERE is_ms_shipped = 0
  AND type IN ('U', 'V', 'P', 'FN', 'IF', 'TF', 'TR', 'PK', 'F', 'UQ', 'C', 'D')
GROUP BY type_desc
ORDER BY type_desc;
GO
