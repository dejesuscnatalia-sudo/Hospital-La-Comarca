/* =====================================================================
   LICORERÍA EL MAGUEY - 06. DATOS DE PRUEBA
   ---------------------------------------------------------------------
   Ejecutar UNA sola vez sobre la base recién creada (tablas vacías),
   después de los scripts 01 a 05.
   Los catálogos se insertan directamente; los pedidos, las ventas y los
   sueldos se registran mediante los procedimientos almacenados para que
   se ejecuten las transacciones, los cálculos de totales y los triggers.
   Los nombres de personas y empresas son ficticios.
   ===================================================================== */
USE LICORERIA_EL_MAGUEY;
GO

IF EXISTS (SELECT 1 FROM dbo.TBL_FORMATO_PAGO)
BEGIN
    RAISERROR ('La base ya contiene datos. Este script es sólo para una base vacía.', 16, 1);
    SET NOEXEC ON;   -- evita ejecutar el resto del script
END;
GO

/* --------------------------- CATÁLOGOS --------------------------- */
INSERT INTO dbo.TBL_FORMATO_PAGO (iID_FORMATO_PAGO, vNOMBRE_FORMATO) VALUES
(1, 'Efectivo'), (2, 'Tarjeta de débito'), (3, 'Tarjeta de crédito'), (4, 'Transferencia');

INSERT INTO dbo.TBL_CLASIFICACION_ALCOHOLES (iID_CLASIFICATION, vNAME_CLASIFICATION) VALUES
(1, 'Destilados'), (2, 'Fermentados'), (3, 'Licores y cremas');

INSERT INTO dbo.TBL_TIPOS_ALCOHOLES (iID_TYPE, vNAME_TYPE, iID_CLASIFICATION) VALUES
(1, 'Tequila', 1), (2, 'Mezcal', 1), (3, 'Whisky', 1), (4, 'Ron', 1),
(5, 'Vodka', 1),   (6, 'Vino tinto', 2), (7, 'Licor de café', 3);

INSERT INTO dbo.TBL_PUESTOS_TRABAJO (iID_PUESTO, vNOMBRE_PUESTO) VALUES
(1, 'Gerente general'), (2, 'Jefe de cajeros'), (3, 'Cajero'), (4, 'Almacenista');
GO

/* ------------------------ PROVEEDORES Y MARCAS ------------------------ */
INSERT INTO dbo.TBL_PROVEEDOR (iID_PROVEEDOR, vNAME_EMPRESA, vNAME_AGENT_VENT, cNUM_TELEFONO,
                               vCORREO_EMPRESA, cCUENTA_CLABE, iID_FORMATO_PAGO) VALUES
(1, 'Distribuidora Agavera del Bajío',            'Martín Salazar Ochoa', '4771234567', 'ventas@agaverabajio.mx',   '012180001234567891', 4),
(2, 'Importadora de Vinos y Licores del Centro',  'Paola Ríos Medina',    '5552345678', 'pedidos@vinoscentro.mx',   '002180009876543210', 4),
(3, 'Comercializadora Licorera del Norte',        'Héctor Garza Treviño', '8183456789', NULL,                       NULL,                 1);

INSERT INTO dbo.TBL_MARCA (iID_MARCA, vNOMBRE_MARCA, iID_PROVEEDOR) VALUES
(1, 'José Cuervo', 1), (2, 'Don Julio', 1), (3, 'Montelobos', 1),
(4, 'Johnnie Walker', 2), (5, 'Casa Madero', 2), (6, 'Bacardí', 3),
(7, 'Absolut', 3), (8, 'Kahlúa', 2);
GO

/* ----------------------------- PRODUCTOS ----------------------------- */
INSERT INTO dbo.TBL_PRODUCTOS (iID_PRODUCTO, vNAME_BOTELLA, iID_TYPE, iID_MARCA, dGRADO_ALCOHOL,
                               iPRESENTACION_ML, siANIO, vREGION, vPAIS, iSTOCK, iPRECIO_ACTUAL) VALUES
( 1, 'Tequila Reposado Tradicional',   1, 1, 38.0,  950, NULL, 'Jalisco',         'México',      24,  389),
( 2, 'Tequila Añejo',                  1, 2, 38.0,  700, NULL, 'Jalisco',         'México',      12,  899),
( 3, 'Tequila 70 Cristalino',          1, 2, 35.0,  700, NULL, 'Jalisco',         'México',       8, 1150),
( 4, 'Mezcal Joven Espadín',           2, 3, 43.2,  700, NULL, 'Oaxaca',          'México',      10,  720),
( 5, 'Whisky Black Label 12 años',     3, 4, 40.0,  750, NULL, 'Escocia',         'Reino Unido',  6,  899),
( 6, 'Whisky Red Label',               3, 4, 40.0,  700, NULL, 'Escocia',         'Reino Unido', 15,  349),
( 7, 'Vino Tinto Cabernet Sauvignon',  6, 5, 13.5,  750, 2022, 'Valle de Parras', 'México',      18,  425),
( 8, 'Ron Carta Blanca',               4, 6, 37.5,  980, NULL, NULL,              'México',      30,  239),
( 9, 'Vodka Original',                 5, 7, 40.0,  750, NULL, NULL,              'Suecia',      20,  329),
(10, 'Licor de Café',                  7, 8, 20.0,  700, NULL, NULL,              'México',       4,  365);
GO

/* ----------------------------- EMPLEADOS ----------------------------- */
INSERT INTO dbo.TBL_EMPLEADO (iID_EMPLEADO, vNOMBRE, vAP_PAT, vAP_MAT, cCURP, cRFC,
                              siDESCANSO_DAY, cTELEFONO, iID_PUESTO) VALUES
(1, 'Laura',  'Herrera', 'Ruiz',  'HERL980312MGTRZZ05', 'HERL980312KP4', 7, '4771112233', 1),
(2, 'Andrea', 'Morales', 'Vega',  'MOVA010825MGTRGN03', 'MOVA010825H17', 1, '4772223344', 2),
(3, 'Carlos', 'Ramírez', 'López', 'RALC990204HGTMPR09', 'RALC990204TT2', 3, '4773334455', 3),
(4, 'Jorge',  'Mendoza', NULL,    'MEXJ950630HGTNXR01', 'MEXJ950630QW8', 2, NULL,         4);
GO

/* ------------------------------ CLIENTES ------------------------------ */
INSERT INTO dbo.TBL_CLIENTE (iID_CLIENTE, vNOMBRE, vAPELLIDO_P, vAPELLIDO_M, cRFC, daFECHA_NAC,
                             cTELEFONO, vCORREO, vRAZON_SOCIAL, cCODIGO_POSTAL) VALUES
(1, 'Público en general', NULL,        NULL,     'XAXX010101000', '1990-01-01', NULL,         NULL,                          NULL,                            NULL),
(2, 'Fernanda',           'Castillo',  'Ortiz',  'CAOF920417MS3', '1992-04-17', '4775556677', 'fernanda.castillo@correo.com', NULL,                           '37160'),
(3, 'Ricardo',            'Navarro',   'Pérez',  'NAPR850923BV1', '1985-09-23', NULL,         'ricardo.navarro@correo.com',  'Eventos Navarro S.A. de C.V.', '37000'),
(4, 'Sofía',              'Gutiérrez', NULL,     'GUXS000101AA1', '2000-01-01', '4778889900', NULL,                          NULL,                            NULL);
GO

/* ------------------- SUELDOS (sp_crud_sueldos, transaccional) ------------------- */
EXEC dbo.sp_crud_sueldos @opciones = 2, @id_empleado = 1, @monto = 18000, @inicio = '2026-01-01';
EXEC dbo.sp_crud_sueldos @opciones = 2, @id_empleado = 2, @monto = 12500, @inicio = '2026-01-01';
EXEC dbo.sp_crud_sueldos @opciones = 2, @id_empleado = 3, @monto =  9500, @inicio = '2026-01-01';
EXEC dbo.sp_crud_sueldos @opciones = 2, @id_empleado = 4, @monto =  9000, @inicio = '2026-01-01';
EXEC dbo.sp_crud_sueldos @opciones = 2, @id_empleado = 3, @monto = 10200, @inicio = '2026-07-01';  -- aumento
GO

/* -------------- PEDIDOS (maestro-detalle con sp_crud_pedidos) -------------- */
DECLARE @dp dbo.type_pedidos_detalle;

INSERT INTO @dp (ID_PEDIDOS_DETALLE, ID_PRODUCTO, CANT_PEDIDO, COSTO_COMPRA) VALUES
(NULL, 1, 12, 250.00), (NULL, 4, 6, 480.00);
EXEC dbo.sp_crud_pedidos @opciones = 2, @id_pedido = 0, @fecha_pedido = '2026-11-10 10:00',
                         @id_proveedor = 1, @detalle = @dp;

DELETE FROM @dp;
INSERT INTO @dp (ID_PEDIDOS_DETALLE, ID_PRODUCTO, CANT_PEDIDO, COSTO_COMPRA) VALUES
(NULL, 5, 6, 610.00);
EXEC dbo.sp_crud_pedidos @opciones = 2, @id_pedido = 0, @fecha_pedido = '2026-11-25 11:30',
                         @id_proveedor = 2, @detalle = @dp;

-- El pedido 1 llega a la tienda (entrada al inventario); el 2 queda pendiente
EXEC dbo.sp_recibir_pedido @id_pedido = 1, @fecha_llegada = '2026-11-12 09:00';
GO

/* -------------- VENTAS (maestro-detalle con sp_crud_ventas) --------------
   El trigger trg_venta_detalle_inventario descuenta el stock en cada una. */
DECLARE @dv dbo.type_venta_detalle;

INSERT INTO @dv VALUES (NULL, 1, 2), (NULL, 8, 1);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @fecha_vent = '2026-11-03 12:15',
     @id_empleado = 3, @id_formato_pago = 1, @id_cliente = 1, @detalle = @dv;

DELETE FROM @dv;
INSERT INTO @dv VALUES (NULL, 4, 1), (NULL, 7, 2);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @fecha_vent = '2026-11-05 18:40',
     @id_empleado = 3, @id_formato_pago = 2, @id_cliente = 2, @detalle = @dv;

DELETE FROM @dv;
INSERT INTO @dv VALUES (NULL, 2, 2), (NULL, 5, 2), (NULL, 9, 3);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @fecha_vent = '2026-11-08 20:05',
     @id_empleado = 2, @id_formato_pago = 3, @id_cliente = 3, @detalle = @dv;

DELETE FROM @dv;
INSERT INTO @dv VALUES (NULL, 6, 2), (NULL, 8, 2);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @fecha_vent = '2026-11-14 13:30',
     @id_empleado = 3, @id_formato_pago = 1, @id_cliente = 1, @detalle = @dv;

DELETE FROM @dv;
INSERT INTO @dv VALUES (NULL, 3, 1), (NULL, 1, 3);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @fecha_vent = '2026-11-21 19:10',
     @id_empleado = 2, @id_formato_pago = 4, @id_cliente = 3, @detalle = @dv;

DELETE FROM @dv;
INSERT INTO @dv VALUES (NULL, 10, 1), (NULL, 9, 1);
EXEC dbo.sp_crud_ventas @opciones = 2, @id_venta = 0, @fecha_vent = '2026-11-28 17:45',
     @id_empleado = 3, @id_formato_pago = 2, @id_cliente = 4, @detalle = @dv;
GO

SET NOEXEC OFF;
GO

/* Resumen de lo cargado */
SELECT 'Productos' AS TABLA, COUNT(*) AS REGISTROS FROM dbo.TBL_PRODUCTOS
UNION ALL SELECT 'Clientes',  COUNT(*) FROM dbo.TBL_CLIENTE
UNION ALL SELECT 'Empleados', COUNT(*) FROM dbo.TBL_EMPLEADO
UNION ALL SELECT 'Pedidos',   COUNT(*) FROM dbo.TBL_PEDIDOS
UNION ALL SELECT 'Ventas',    COUNT(*) FROM dbo.TBL_VENTA
UNION ALL SELECT 'Sueldos',   COUNT(*) FROM dbo.TBL_SUELDOS_HIST;
GO
