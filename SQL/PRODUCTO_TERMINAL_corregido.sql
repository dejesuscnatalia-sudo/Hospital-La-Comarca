/* =====================================================================
   LICORERIA EL MAGUEY - Script corregido
   ---------------------------------------------------------------------
   Cambios respecto al original (ver README.md para el detalle):
   - Todas las FK / CHECK / SP usan los nombres con prefijo (iID_TYPE, vNAME_...)
   - TBL_CLIENTE: DEFAULT y UNIQUE filtrado corregidos (sintaxis válida)
   - RAISERROR con severidad 16 (con 1 no entra al CATCH)
   - CATCH: IF @@TRANCOUNT > 0 ROLLBACK + THROW (para que C# reciba el error)
   - Opción 1 de todos los SP: @id = 0 devuelve todos los registros
   - Maestro-detalle: IDs de detalle generados con ROW_NUMBER(), se inserta iID_PRODUCTO
   - sp_crud_ventas recibe @id_cliente (la columna es NOT NULL)
   - sp_crud_productos recibe @precio_actual y @stock (iPRECIO_ACTUAL es NOT NULL)
   - Nuevo sp_crud_cliente (no existía y Ventas lo necesita)
   ===================================================================== */

CREATE DATABASE LICORERIA_EL_MAGUEY;
GO
USE LICORERIA_EL_MAGUEY;
GO

/* =====================================================================
   1. CATÁLOGOS
   ===================================================================== */
CREATE TABLE TBL_CLASIFICACION_ALCOHOLES(
    iID_CLASIFICATION    INT         NOT NULL PRIMARY KEY,
    vNAME_CLASIFICATION  VARCHAR(40) NOT NULL
);
GO

CREATE TABLE TBL_TIPOS_ALCOHOLES(
    iID_TYPE             INT         NOT NULL PRIMARY KEY,
    vNAME_TYPE           VARCHAR(60) NOT NULL,
    iID_CLASIFICATION    INT         NOT NULL,
    FOREIGN KEY (iID_CLASIFICATION) REFERENCES TBL_CLASIFICACION_ALCOHOLES(iID_CLASIFICATION)
);
GO

CREATE TABLE TBL_PUESTOS_TRABAJO(
    iID_PUESTO       INT         NOT NULL PRIMARY KEY,
    vNOMBRE_PUESTO   VARCHAR(80) NOT NULL
);
GO

CREATE TABLE TBL_FORMATO_PAGO(
    iID_FORMATO_PAGO INT         NOT NULL PRIMARY KEY,
    vNOMBRE_FORMATO  VARCHAR(35) NOT NULL      -- antes iNOMBRE_FORMATO (es texto, no int)
);
GO

/* =====================================================================
   2. PROVEEDORES Y MARCAS
   ===================================================================== */
CREATE TABLE TBL_PROVEEDOR(
    iID_PROVEEDOR    INT          NOT NULL PRIMARY KEY,
    vNAME_EMPRESA    VARCHAR(90)  NOT NULL
        CONSTRAINT UQ_PROVEEDOR_EMPRESA UNIQUE,
    vNAME_AGENT_VENT VARCHAR(90)  NOT NULL,
    cNUM_TELEFONO    CHAR(10)     NOT NULL
        CONSTRAINT CK_PROVEEDOR_TEL CHECK (LEN(cNUM_TELEFONO) = 10 AND cNUM_TELEFONO NOT LIKE '%[^0-9]%'),
    vCORREO_EMPRESA  VARCHAR(100) NULL,
    cCUENTA_CLABE    CHAR(18)     NULL
        CONSTRAINT CK_PROVEEDOR_CLABE CHECK (cCUENTA_CLABE IS NULL OR (LEN(cCUENTA_CLABE) = 18 AND cCUENTA_CLABE NOT LIKE '%[^0-9]%')),
    iID_FORMATO_PAGO INT          NOT NULL,
    FOREIGN KEY (iID_FORMATO_PAGO) REFERENCES TBL_FORMATO_PAGO(iID_FORMATO_PAGO)
);
GO
-- UNIQUE que permite varios NULL
CREATE UNIQUE INDEX UQ_PROVEEDOR_CLABE  ON TBL_PROVEEDOR(cCUENTA_CLABE)   WHERE cCUENTA_CLABE   IS NOT NULL;
CREATE UNIQUE INDEX UQ_PROVEEDOR_CORREO ON TBL_PROVEEDOR(vCORREO_EMPRESA) WHERE vCORREO_EMPRESA IS NOT NULL;
GO

CREATE TABLE TBL_MARCA(
    iID_MARCA        INT          NOT NULL PRIMARY KEY,
    vNOMBRE_MARCA    VARCHAR(100) NOT NULL
        CONSTRAINT UQ_MARCA_NOMBRE UNIQUE,
    iID_PROVEEDOR    INT          NOT NULL,
    FOREIGN KEY (iID_PROVEEDOR) REFERENCES TBL_PROVEEDOR(iID_PROVEEDOR)
);
GO

/* =====================================================================
   3. PRODUCTOS
   ===================================================================== */
CREATE TABLE TBL_PRODUCTOS(
    iID_PRODUCTO     INT           NOT NULL PRIMARY KEY,
    vNAME_BOTELLA    VARCHAR(60)   NOT NULL,
    iID_TYPE         INT           NOT NULL,
    iID_MARCA        INT           NOT NULL,
    dGRADO_ALCOHOL   DECIMAL(4,1)  NOT NULL
        CONSTRAINT CK_PRODUCTOS_GRADO CHECK (dGRADO_ALCOHOL > 0 AND dGRADO_ALCOHOL <= 100),
    iPRESENTACION_ML INT           NOT NULL,
    siANIO           SMALLINT      NULL,
    vREGION          VARCHAR(60)   NULL,
    vPAIS            VARCHAR(80)   NULL,
    bESTADO          BIT           NOT NULL
        CONSTRAINT DF_PRODUCTOS_ESTADO DEFAULT (1),
    iSTOCK           INT           NOT NULL
        CONSTRAINT CK_CANT         CHECK (iSTOCK >= 0)
        CONSTRAINT DF_CANT_INGRESO DEFAULT (5),
    iPRECIO_ACTUAL   INT           NOT NULL
        CONSTRAINT CK_PREC_ACT CHECK (iPRECIO_ACTUAL > 0),
    FOREIGN KEY (iID_TYPE)  REFERENCES TBL_TIPOS_ALCOHOLES(iID_TYPE),
    FOREIGN KEY (iID_MARCA) REFERENCES TBL_MARCA(iID_MARCA)
);
GO

/* =====================================================================
   4. PEDIDOS (maestro-detalle)
   ===================================================================== */
CREATE TABLE TBL_PEDIDOS(
    iID_PEDIDO            INT      NOT NULL PRIMARY KEY,
    dtFECHA_PEDIDO        DATETIME NOT NULL
        CONSTRAINT DF_PEDIDOS_FECHA DEFAULT (GETDATE()),
    iID_PROVEEDOR         INT      NOT NULL,
    dtFECHA_LIQUIDACION   DATETIME NULL,
    dtFECHA_LLEGADAPED    DATETIME NULL,
    iTOTAL_LIQUIDAR       INT      NULL
        CONSTRAINT CK_LIQUIDAR_PEDIDOS CHECK (iTOTAL_LIQUIDAR >= 0),
    FOREIGN KEY (iID_PROVEEDOR) REFERENCES TBL_PROVEEDOR(iID_PROVEEDOR),
    CONSTRAINT CK_PEDIDOS_LIQ     CHECK (dtFECHA_LIQUIDACION IS NULL OR dtFECHA_LIQUIDACION >= dtFECHA_PEDIDO),
    CONSTRAINT CK_PEDIDOS_LLEGADA CHECK (dtFECHA_LLEGADAPED  IS NULL OR dtFECHA_LLEGADAPED  >= dtFECHA_PEDIDO)
);
GO

CREATE TABLE TBL_PEDIDOS_DETALLE(
    iID_PEDIDOS_DETALLE  INT           NOT NULL PRIMARY KEY,
    iID_PEDIDO           INT           NOT NULL,
    iID_PRODUCTO         INT           NOT NULL,
    iCANT_PEDIDO         INT           NOT NULL
        CONSTRAINT CK_PEDDET_CANT CHECK (iCANT_PEDIDO > 0),
    dCOSTO_COMPRA        DECIMAL(10,2) NOT NULL
        CONSTRAINT CK_PED_COSTO CHECK (dCOSTO_COMPRA > 0),
    FOREIGN KEY (iID_PEDIDO)   REFERENCES TBL_PEDIDOS(iID_PEDIDO),
    FOREIGN KEY (iID_PRODUCTO) REFERENCES TBL_PRODUCTOS(iID_PRODUCTO)
);
GO

/* =====================================================================
   5. EMPLEADOS
   ===================================================================== */
CREATE TABLE TBL_EMPLEADO(
    iID_EMPLEADO     INT         NOT NULL PRIMARY KEY,
    vNOMBRE          VARCHAR(35) NOT NULL,
    vAP_PAT          VARCHAR(35) NOT NULL,
    vAP_MAT          VARCHAR(35) NULL,
    cCURP            CHAR(18)    NOT NULL
        CONSTRAINT UQ_EMPLEADO_CURP UNIQUE
        CONSTRAINT CK_EMPLEADO_CURP CHECK (LEN(cCURP) = 18),
    cRFC             CHAR(13)    NOT NULL
        CONSTRAINT CK_EMPLEADO_RFC CHECK (LEN(cRFC) = 13),
    siDESCANSO_DAY   SMALLINT    NOT NULL
        CONSTRAINT CK_EMPLEADO_DESCANSO CHECK (siDESCANSO_DAY BETWEEN 1 AND 7),
    cTELEFONO        CHAR(10)    NULL
        CONSTRAINT CK_EMPLEADO_TEL CHECK (cTELEFONO IS NULL OR LEN(cTELEFONO) = 10),
    daFECHA_BAJA     DATE        NULL,
    bESTADO          BIT         NOT NULL
        CONSTRAINT DF_EMPLEADO_ESTADO DEFAULT (1),
    iID_PUESTO       INT         NOT NULL,
    FOREIGN KEY (iID_PUESTO) REFERENCES TBL_PUESTOS_TRABAJO(iID_PUESTO)
);
GO

CREATE TABLE TBL_SUELDOS_HIST(
    iID_HIST          INT           NOT NULL,
    iID_EMPLEADO      INT           NOT NULL,
    dMONTO            DECIMAL(10,2) NOT NULL,
    daINICIO_VIGENCIA DATE          NOT NULL,
    daFINAL_VIGENCIA  DATE          NULL,
    CONSTRAINT FK_HIST_EMP     FOREIGN KEY (iID_EMPLEADO) REFERENCES TBL_EMPLEADO(iID_EMPLEADO),
    CONSTRAINT PK_SUELDOS_HIST PRIMARY KEY (iID_HIST),
    CONSTRAINT UQ_SUELDO_EMP   UNIQUE (iID_HIST, iID_EMPLEADO)
);
GO

/* =====================================================================
   6. CLIENTES
   ===================================================================== */
CREATE TABLE TBL_CLIENTE(
    iID_CLIENTE      INT          NOT NULL PRIMARY KEY,
    vNOMBRE          VARCHAR(35)  NOT NULL,
    vAPELLIDO_P      VARCHAR(35)  NULL,
    vAPELLIDO_M      VARCHAR(35)  NULL,
    cRFC             CHAR(13)     NOT NULL
        CONSTRAINT CK_CLIENTE_RFC CHECK (LEN(cRFC) = 13),
    daFECHA_NAC      DATE         NOT NULL
        CONSTRAINT CK_CLIENTE_EDAD CHECK (DATEDIFF(YEAR, daFECHA_NAC, GETDATE()) >= 18),
    cTELEFONO        CHAR(10)     NULL
        CONSTRAINT CK_CLIENTE_TEL CHECK (cTELEFONO IS NULL OR (LEN(cTELEFONO) = 10 AND cTELEFONO NOT LIKE '%[^0-9]%')),
    vCORREO          VARCHAR(100) NULL,
    vRAZON_SOCIAL    VARCHAR(120) NULL,
    cCODIGO_POSTAL   CHAR(5)      NULL,
    dtFECHA_REGISTRO DATETIME     NOT NULL
        CONSTRAINT DF_CLIENTE_FECHA DEFAULT (GETDATE()),
    bESTADO          BIT          NOT NULL
        CONSTRAINT DF_CLIENTE_ESTADO DEFAULT (1)
);
GO
-- Un CONSTRAINT UNIQUE no acepta WHERE; se hace con índice filtrado
CREATE UNIQUE INDEX UQ_CLIENTE_CORREO ON TBL_CLIENTE(vCORREO) WHERE vCORREO IS NOT NULL;
GO

/* =====================================================================
   7. VENTAS (maestro-detalle)
   ===================================================================== */
CREATE TABLE TBL_VENTA(
    iID_VENTA        INT           NOT NULL PRIMARY KEY,
    dtFECHA_VENT     DATETIME      NOT NULL
        CONSTRAINT DF_VENTA_FECHA DEFAULT (GETDATE()),
    iID_EMPLEADO     INT           NOT NULL,
    iID_FORMATO_PAGO INT           NOT NULL,
    dTOTAL           DECIMAL(14,2) NULL
        CONSTRAINT CK_TOTAL CHECK (dTOTAL > 0),
    iID_CLIENTE      INT           NOT NULL,
    FOREIGN KEY (iID_EMPLEADO)     REFERENCES TBL_EMPLEADO(iID_EMPLEADO),
    FOREIGN KEY (iID_FORMATO_PAGO) REFERENCES TBL_FORMATO_PAGO(iID_FORMATO_PAGO),
    FOREIGN KEY (iID_CLIENTE)      REFERENCES TBL_CLIENTE(iID_CLIENTE)
);
GO

CREATE TABLE TBL_VENTA_DETALLE(
    iID_VENTA_DETALLE INT           NOT NULL PRIMARY KEY,
    iID_VENTA         INT           NOT NULL,
    iID_PRODUCTO      INT           NOT NULL,
    siCANT_VENTA      SMALLINT      NOT NULL
        CONSTRAINT CK_VENTDET_CANT CHECK (siCANT_VENTA > 0),
    dPRECIO_VENTA     DECIMAL(12,2) NULL
        CONSTRAINT CK_PRECIO_V CHECK (dPRECIO_VENTA >= 0),
    FOREIGN KEY (iID_VENTA)    REFERENCES TBL_VENTA(iID_VENTA),
    FOREIGN KEY (iID_PRODUCTO) REFERENCES TBL_PRODUCTOS(iID_PRODUCTO)
);
GO

/* =====================================================================
   TIPOS TABLA (los detalles llegan desde C# como DataTable)
   El orden de las columnas DEBE coincidir con el DataTable de C#.
   ===================================================================== */
CREATE TYPE dbo.type_pedidos_detalle AS TABLE(
    ID_PEDIDOS_DETALLE  INT           NULL,
    ID_PRODUCTO         INT           NOT NULL,
    CANT_PEDIDO         INT           NOT NULL,
    COSTO_COMPRA        DECIMAL(10,2) NOT NULL
);
GO
CREATE TYPE dbo.type_venta_detalle AS TABLE(
    ID_VENTA_DETALLE    INT           NULL,
    ID_PRODUCTO         INT           NOT NULL,
    CANT_VENTA          SMALLINT      NOT NULL
);
GO

/* =====================================================================
   PROCEDIMIENTOS ALMACENADOS
   Convención: @opciones 1 = consultar (id 0 = todos), 2 = insertar/actualizar,
               3 = eliminar / dar de baja, 4 = reactivar
   ===================================================================== */

CREATE OR ALTER PROCEDURE sp_crud_clasificacion
    @opciones           INT         = 1,
    @id_clasificacion   INT         = 0,
    @name_clasificacion VARCHAR(40) = ''
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT * FROM TBL_CLASIFICACION_ALCOHOLES
            WHERE @id_clasificacion = 0 OR iID_CLASIFICATION = @id_clasificacion;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_CLASIFICACION_ALCOHOLES WHERE iID_CLASIFICATION = @id_clasificacion)
                UPDATE TBL_CLASIFICACION_ALCOHOLES
                SET vNAME_CLASIFICATION = @name_clasificacion
                WHERE iID_CLASIFICATION = @id_clasificacion;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_CLASIFICATION), 0) + 1 FROM TBL_CLASIFICACION_ALCOHOLES WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_CLASIFICACION_ALCOHOLES (iID_CLASIFICATION, vNAME_CLASIFICATION)
                VALUES (@contador, @name_clasificacion);
            END
        END
        ELSE IF @opciones = 3
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM TBL_CLASIFICACION_ALCOHOLES WHERE iID_CLASIFICATION = @id_clasificacion)
                RAISERROR ('La clasificación no existe.', 16, 1);
            DELETE FROM TBL_CLASIFICACION_ALCOHOLES WHERE iID_CLASIFICATION = @id_clasificacion;
        END
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_tipos
    @opciones           INT         = 1,
    @id_type            INT         = 0,
    @name_type          VARCHAR(60) = '',
    @id_clasificacion   INT         = 0
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT T.*, C.vNAME_CLASIFICATION
            FROM TBL_TIPOS_ALCOHOLES T
            INNER JOIN TBL_CLASIFICACION_ALCOHOLES C ON C.iID_CLASIFICATION = T.iID_CLASIFICATION
            WHERE @id_type = 0 OR T.iID_TYPE = @id_type;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_TIPOS_ALCOHOLES WHERE iID_TYPE = @id_type)
                UPDATE TBL_TIPOS_ALCOHOLES
                SET vNAME_TYPE        = @name_type,
                    iID_CLASIFICATION = @id_clasificacion
                WHERE iID_TYPE = @id_type;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_TYPE), 0) + 1 FROM TBL_TIPOS_ALCOHOLES WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_TIPOS_ALCOHOLES (iID_TYPE, vNAME_TYPE, iID_CLASIFICATION)
                VALUES (@contador, @name_type, @id_clasificacion);
            END
        END
        ELSE IF @opciones = 3
            DELETE FROM TBL_TIPOS_ALCOHOLES WHERE iID_TYPE = @id_type;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_puestos
    @opciones       INT         = 1,
    @id_puesto      INT         = 0,
    @nombre_puesto  VARCHAR(80) = ''
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT * FROM TBL_PUESTOS_TRABAJO
            WHERE @id_puesto = 0 OR iID_PUESTO = @id_puesto;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_PUESTOS_TRABAJO WHERE iID_PUESTO = @id_puesto)
                UPDATE TBL_PUESTOS_TRABAJO
                SET vNOMBRE_PUESTO = @nombre_puesto
                WHERE iID_PUESTO = @id_puesto;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_PUESTO), 0) + 1 FROM TBL_PUESTOS_TRABAJO WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_PUESTOS_TRABAJO (iID_PUESTO, vNOMBRE_PUESTO)
                VALUES (@contador, @nombre_puesto);
            END
        END
        ELSE IF @opciones = 3
            DELETE FROM TBL_PUESTOS_TRABAJO WHERE iID_PUESTO = @id_puesto;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_form_pago
    @opciones        INT         = 1,
    @id_pago         INT         = 0,
    @nombre_formato  VARCHAR(35) = ''
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT * FROM TBL_FORMATO_PAGO
            WHERE @id_pago = 0 OR iID_FORMATO_PAGO = @id_pago;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_FORMATO_PAGO WHERE iID_FORMATO_PAGO = @id_pago)
                UPDATE TBL_FORMATO_PAGO
                SET vNOMBRE_FORMATO = @nombre_formato
                WHERE iID_FORMATO_PAGO = @id_pago;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_FORMATO_PAGO), 0) + 1 FROM TBL_FORMATO_PAGO WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_FORMATO_PAGO (iID_FORMATO_PAGO, vNOMBRE_FORMATO)
                VALUES (@contador, @nombre_formato);
            END
        END
        ELSE IF @opciones = 3
            DELETE FROM TBL_FORMATO_PAGO WHERE iID_FORMATO_PAGO = @id_pago;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_proveedor
    @opciones        INT          = 1,
    @id_proveedor    INT          = 0,
    @name_empresa    VARCHAR(90)  = '',
    @name_agent_vent VARCHAR(90)  = '',
    @num_telefono    CHAR(10)     = '',
    @correo_empresa  VARCHAR(100) = NULL,
    @cuenta_clabe    CHAR(18)     = NULL,
    @id_formato_pago INT          = 0
AS
BEGIN
    SET NOCOUNT ON;
    -- '' se convierte en NULL para no romper los índices UNIQUE filtrados ni el CHECK de la CLABE
    SET @correo_empresa = NULLIF(LTRIM(RTRIM(@correo_empresa)), '');
    SET @cuenta_clabe   = NULLIF(LTRIM(RTRIM(@cuenta_clabe)), '');
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT P.*, F.vNOMBRE_FORMATO
            FROM TBL_PROVEEDOR P
            INNER JOIN TBL_FORMATO_PAGO F ON F.iID_FORMATO_PAGO = P.iID_FORMATO_PAGO
            WHERE @id_proveedor = 0 OR P.iID_PROVEEDOR = @id_proveedor;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_PROVEEDOR WHERE iID_PROVEEDOR = @id_proveedor)
                UPDATE TBL_PROVEEDOR
                SET vNAME_EMPRESA    = @name_empresa,
                    vNAME_AGENT_VENT = @name_agent_vent,
                    cNUM_TELEFONO    = @num_telefono,
                    vCORREO_EMPRESA  = @correo_empresa,
                    cCUENTA_CLABE    = @cuenta_clabe,
                    iID_FORMATO_PAGO = @id_formato_pago
                WHERE iID_PROVEEDOR = @id_proveedor;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_PROVEEDOR), 0) + 1 FROM TBL_PROVEEDOR WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_PROVEEDOR (iID_PROVEEDOR, vNAME_EMPRESA, vNAME_AGENT_VENT, cNUM_TELEFONO,
                                           vCORREO_EMPRESA, cCUENTA_CLABE, iID_FORMATO_PAGO)
                VALUES (@contador, @name_empresa, @name_agent_vent, @num_telefono,
                        @correo_empresa, @cuenta_clabe, @id_formato_pago);
            END
        END
        ELSE IF @opciones = 3
            DELETE FROM TBL_PROVEEDOR WHERE iID_PROVEEDOR = @id_proveedor;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_marca
    @opciones       INT          = 1,
    @id_marca       INT          = 0,
    @nombre_marca   VARCHAR(100) = '',
    @id_proveedor   INT          = 0
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT M.*, P.vNAME_EMPRESA
            FROM TBL_MARCA M
            INNER JOIN TBL_PROVEEDOR P ON P.iID_PROVEEDOR = M.iID_PROVEEDOR
            WHERE @id_marca = 0 OR M.iID_MARCA = @id_marca;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_MARCA WHERE iID_MARCA = @id_marca)
                UPDATE TBL_MARCA
                SET vNOMBRE_MARCA = @nombre_marca,
                    iID_PROVEEDOR = @id_proveedor
                WHERE iID_MARCA = @id_marca;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_MARCA), 0) + 1 FROM TBL_MARCA WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_MARCA (iID_MARCA, vNOMBRE_MARCA, iID_PROVEEDOR)
                VALUES (@contador, @nombre_marca, @id_proveedor);
            END
        END
        ELSE IF @opciones = 3
            DELETE FROM TBL_MARCA WHERE iID_MARCA = @id_marca;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_productos
    @opciones         INT          = 1,
    @id_producto      INT          = 0,
    @name_botella     VARCHAR(60)  = '',
    @id_type          INT          = 0,
    @id_marca         INT          = 0,
    @grado_alcohol    DECIMAL(4,1) = 0,
    @presentacion_ml  INT          = 0,
    @anio             SMALLINT     = NULL,
    @region           VARCHAR(60)  = NULL,
    @pais             VARCHAR(80)  = NULL,
    @precio_actual    INT          = 0,       -- NUEVO: la columna es NOT NULL
    @stock            INT          = NULL     -- NUEVO: NULL = no tocar (en alta usa 5, como el DEFAULT)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT P.*, T.vNAME_TYPE, M.vNOMBRE_MARCA
            FROM TBL_PRODUCTOS P
            INNER JOIN TBL_TIPOS_ALCOHOLES T ON T.iID_TYPE  = P.iID_TYPE
            INNER JOIN TBL_MARCA           M ON M.iID_MARCA = P.iID_MARCA
            WHERE @id_producto = 0 OR P.iID_PRODUCTO = @id_producto;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_PRODUCTOS WHERE iID_PRODUCTO = @id_producto)
                UPDATE TBL_PRODUCTOS
                SET vNAME_BOTELLA    = @name_botella,
                    iID_TYPE         = @id_type,
                    iID_MARCA        = @id_marca,
                    dGRADO_ALCOHOL   = @grado_alcohol,
                    iPRESENTACION_ML = @presentacion_ml,
                    siANIO           = @anio,
                    vREGION          = @region,
                    vPAIS            = @pais,
                    iPRECIO_ACTUAL   = @precio_actual,
                    iSTOCK           = ISNULL(@stock, iSTOCK)
                WHERE iID_PRODUCTO = @id_producto;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_PRODUCTO), 0) + 1 FROM TBL_PRODUCTOS WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_PRODUCTOS (iID_PRODUCTO, vNAME_BOTELLA, iID_TYPE, iID_MARCA, dGRADO_ALCOHOL,
                                           iPRESENTACION_ML, siANIO, vREGION, vPAIS, iPRECIO_ACTUAL, iSTOCK)
                VALUES (@contador, @name_botella, @id_type, @id_marca, @grado_alcohol,
                        @presentacion_ml, @anio, @region, @pais, @precio_actual, ISNULL(@stock, 5));
            END
        END
        ELSE IF @opciones = 3   -- DAR DE BAJA
            UPDATE TBL_PRODUCTOS SET bESTADO = 0 WHERE iID_PRODUCTO = @id_producto;
        ELSE IF @opciones = 4   -- REACTIVAR
            UPDATE TBL_PRODUCTOS SET bESTADO = 1 WHERE iID_PRODUCTO = @id_producto;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_empleado
    @opciones      INT         = 1,
    @id_empleado   INT         = 0,
    @nombre        VARCHAR(35) = '',
    @ap_pat        VARCHAR(35) = '',
    @ap_mat        VARCHAR(35) = NULL,
    @curp          CHAR(18)    = '',
    @rfc           CHAR(13)    = '',
    @descanso_day  SMALLINT    = 0,
    @telefono      CHAR(10)    = NULL,
    @id_puesto     INT         = 0
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT E.*, P.vNOMBRE_PUESTO
            FROM TBL_EMPLEADO E
            INNER JOIN TBL_PUESTOS_TRABAJO P ON P.iID_PUESTO = E.iID_PUESTO
            WHERE @id_empleado = 0 OR E.iID_EMPLEADO = @id_empleado;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_EMPLEADO WHERE iID_EMPLEADO = @id_empleado)
                UPDATE TBL_EMPLEADO
                SET vNOMBRE        = @nombre,
                    vAP_PAT        = @ap_pat,
                    vAP_MAT        = @ap_mat,
                    cCURP          = @curp,
                    cRFC           = @rfc,
                    siDESCANSO_DAY = @descanso_day,
                    cTELEFONO      = @telefono,
                    iID_PUESTO     = @id_puesto
                WHERE iID_EMPLEADO = @id_empleado;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_EMPLEADO), 0) + 1 FROM TBL_EMPLEADO WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_EMPLEADO (iID_EMPLEADO, vNOMBRE, vAP_PAT, vAP_MAT, cCURP, cRFC,
                                          siDESCANSO_DAY, cTELEFONO, iID_PUESTO)
                VALUES (@contador, @nombre, @ap_pat, @ap_mat, @curp, @rfc,
                        @descanso_day, @telefono, @id_puesto);
            END
        END
        ELSE IF @opciones = 3
            UPDATE TBL_EMPLEADO
            SET bESTADO = 0, daFECHA_BAJA = CAST(GETDATE() AS DATE)
            WHERE iID_EMPLEADO = @id_empleado;
        ELSE IF @opciones = 4
            UPDATE TBL_EMPLEADO
            SET bESTADO = 1, daFECHA_BAJA = NULL
            WHERE iID_EMPLEADO = @id_empleado;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

-- NUEVO: no había procedimiento para clientes y TBL_VENTA lo requiere
CREATE OR ALTER PROCEDURE sp_crud_cliente
    @opciones       INT          = 1,
    @id_cliente     INT          = 0,
    @nombre         VARCHAR(35)  = '',
    @apellido_p     VARCHAR(35)  = NULL,
    @apellido_m     VARCHAR(35)  = NULL,
    @rfc            CHAR(13)     = '',
    @fecha_nac      DATE         = NULL,
    @telefono       CHAR(10)     = NULL,
    @correo         VARCHAR(100) = NULL,
    @razon_social   VARCHAR(120) = NULL,
    @codigo_postal  CHAR(5)      = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @correo = NULLIF(LTRIM(RTRIM(@correo)), '');
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1
            SELECT * FROM TBL_CLIENTE
            WHERE @id_cliente = 0 OR iID_CLIENTE = @id_cliente;
        ELSE IF @opciones = 2
        BEGIN
            IF EXISTS (SELECT 1 FROM TBL_CLIENTE WHERE iID_CLIENTE = @id_cliente)
                UPDATE TBL_CLIENTE
                SET vNOMBRE        = @nombre,
                    vAPELLIDO_P    = @apellido_p,
                    vAPELLIDO_M    = @apellido_m,
                    cRFC           = @rfc,
                    daFECHA_NAC    = @fecha_nac,
                    cTELEFONO      = @telefono,
                    vCORREO        = @correo,
                    vRAZON_SOCIAL  = @razon_social,
                    cCODIGO_POSTAL = @codigo_postal
                WHERE iID_CLIENTE = @id_cliente;
            ELSE
            BEGIN
                DECLARE @contador INT =
                    (SELECT ISNULL(MAX(iID_CLIENTE), 0) + 1 FROM TBL_CLIENTE WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_CLIENTE (iID_CLIENTE, vNOMBRE, vAPELLIDO_P, vAPELLIDO_M, cRFC, daFECHA_NAC,
                                         cTELEFONO, vCORREO, vRAZON_SOCIAL, cCODIGO_POSTAL)
                VALUES (@contador, @nombre, @apellido_p, @apellido_m, @rfc, @fecha_nac,
                        @telefono, @correo, @razon_social, @codigo_postal);
            END
        END
        ELSE IF @opciones = 3
            UPDATE TBL_CLIENTE SET bESTADO = 0 WHERE iID_CLIENTE = @id_cliente;
        ELSE IF @opciones = 4
            UPDATE TBL_CLIENTE SET bESTADO = 1 WHERE iID_CLIENTE = @id_cliente;
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

/* ------------------------- MAESTRO-DETALLE ------------------------- */

CREATE OR ALTER PROCEDURE sp_crud_pedidos
    @opciones           INT                       = 1,
    @id_pedido          INT                       = 0,
    @fecha_pedido       DATETIME                  = NULL,
    @id_proveedor       INT                       = 0,
    @fecha_liquidacion  DATETIME                  = NULL,
    @fecha_llegadaped   DATETIME                  = NULL,
    @detalle            dbo.type_pedidos_detalle  READONLY
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1              -- CONSULTAR: 1er resultado = encabezados, 2do = detalle
        BEGIN
            SELECT P.*, PR.vNAME_EMPRESA
            FROM TBL_PEDIDOS P
            INNER JOIN TBL_PROVEEDOR PR ON PR.iID_PROVEEDOR = P.iID_PROVEEDOR
            WHERE @id_pedido = 0 OR P.iID_PEDIDO = @id_pedido
            ORDER BY P.iID_PEDIDO DESC;

            SELECT D.*, PR.vNAME_BOTELLA
            FROM TBL_PEDIDOS_DETALLE D
            INNER JOIN TBL_PRODUCTOS PR ON PR.iID_PRODUCTO = D.iID_PRODUCTO
            WHERE D.iID_PEDIDO = @id_pedido;
        END
        ELSE IF @opciones = 2         -- INSERTAR / ACTUALIZAR
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM @detalle)
                RAISERROR ('El pedido debe tener al menos un producto.', 16, 1);

            IF EXISTS (SELECT 1 FROM TBL_PEDIDOS WHERE iID_PEDIDO = @id_pedido)
            BEGIN
                UPDATE TBL_PEDIDOS
                SET dtFECHA_PEDIDO      = ISNULL(@fecha_pedido, dtFECHA_PEDIDO),
                    iID_PROVEEDOR       = @id_proveedor,
                    dtFECHA_LIQUIDACION = @fecha_liquidacion,
                    dtFECHA_LLEGADAPED  = @fecha_llegadaped
                WHERE iID_PEDIDO = @id_pedido;

                DELETE FROM TBL_PEDIDOS_DETALLE WHERE iID_PEDIDO = @id_pedido;  -- se reemplaza el detalle completo
            END
            ELSE
            BEGIN
                SET @id_pedido = (SELECT ISNULL(MAX(iID_PEDIDO), 0) + 1 FROM TBL_PEDIDOS WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_PEDIDOS (iID_PEDIDO, dtFECHA_PEDIDO, iID_PROVEEDOR, dtFECHA_LIQUIDACION, dtFECHA_LLEGADAPED)
                VALUES (@id_pedido, ISNULL(@fecha_pedido, GETDATE()), @id_proveedor, @fecha_liquidacion, @fecha_llegadaped);
            END

            -- IDs de detalle: siguiente MAX + número de renglón
            DECLARE @max_det INT =
                (SELECT ISNULL(MAX(iID_PEDIDOS_DETALLE), 0) FROM TBL_PEDIDOS_DETALLE WITH (UPDLOCK, HOLDLOCK));
            INSERT INTO TBL_PEDIDOS_DETALLE (iID_PEDIDOS_DETALLE, iID_PEDIDO, iID_PRODUCTO, iCANT_PEDIDO, dCOSTO_COMPRA)
            SELECT @max_det + ROW_NUMBER() OVER (ORDER BY (SELECT NULL)),
                   @id_pedido, ID_PRODUCTO, CANT_PEDIDO, COSTO_COMPRA
            FROM @detalle;

            -- Total a liquidar = suma de cantidad * costo
            UPDATE TBL_PEDIDOS
            SET iTOTAL_LIQUIDAR = (SELECT CAST(ROUND(SUM(iCANT_PEDIDO * dCOSTO_COMPRA), 0) AS INT)
                                   FROM TBL_PEDIDOS_DETALLE WHERE iID_PEDIDO = @id_pedido)
            WHERE iID_PEDIDO = @id_pedido;
        END
        ELSE IF @opciones = 3
        BEGIN
            DELETE FROM TBL_PEDIDOS_DETALLE WHERE iID_PEDIDO = @id_pedido;
            DELETE FROM TBL_PEDIDOS         WHERE iID_PEDIDO = @id_pedido;
        END
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE sp_crud_ventas
    @opciones         INT                     = 1,
    @id_venta         INT                     = 0,
    @fecha_vent       DATETIME                = NULL,
    @id_empleado      INT                     = 0,
    @id_formato_pago  INT                     = 0,
    @id_cliente       INT                     = 0,     -- NUEVO: iID_CLIENTE es NOT NULL
    @detalle          dbo.type_venta_detalle  READONLY
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF @opciones = 1              -- CONSULTAR: 1er resultado = encabezados, 2do = detalle
        BEGIN
            SELECT V.*,
                   E.vNOMBRE + ' ' + E.vAP_PAT AS EMPLEADO,
                   C.vNOMBRE + ISNULL(' ' + C.vAPELLIDO_P, '') AS CLIENTE,
                   F.vNOMBRE_FORMATO
            FROM TBL_VENTA V
            INNER JOIN TBL_EMPLEADO     E ON E.iID_EMPLEADO     = V.iID_EMPLEADO
            INNER JOIN TBL_CLIENTE      C ON C.iID_CLIENTE      = V.iID_CLIENTE
            INNER JOIN TBL_FORMATO_PAGO F ON F.iID_FORMATO_PAGO = V.iID_FORMATO_PAGO
            WHERE @id_venta = 0 OR V.iID_VENTA = @id_venta
            ORDER BY V.iID_VENTA DESC;

            SELECT D.*, P.vNAME_BOTELLA
            FROM TBL_VENTA_DETALLE D
            INNER JOIN TBL_PRODUCTOS P ON P.iID_PRODUCTO = D.iID_PRODUCTO
            WHERE D.iID_VENTA = @id_venta;
        END
        ELSE IF @opciones = 2         -- INSERTAR / ACTUALIZAR
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM @detalle)
                RAISERROR ('La venta debe tener al menos un producto.', 16, 1);

            IF EXISTS (SELECT 1 FROM TBL_VENTA WHERE iID_VENTA = @id_venta)
            BEGIN
                UPDATE TBL_VENTA
                SET dtFECHA_VENT     = ISNULL(@fecha_vent, dtFECHA_VENT),
                    iID_EMPLEADO     = @id_empleado,
                    iID_FORMATO_PAGO = @id_formato_pago,
                    iID_CLIENTE      = @id_cliente
                WHERE iID_VENTA = @id_venta;

                DELETE FROM TBL_VENTA_DETALLE WHERE iID_VENTA = @id_venta;
            END
            ELSE
            BEGIN
                SET @id_venta = (SELECT ISNULL(MAX(iID_VENTA), 0) + 1 FROM TBL_VENTA WITH (UPDLOCK, HOLDLOCK));
                INSERT INTO TBL_VENTA (iID_VENTA, dtFECHA_VENT, iID_EMPLEADO, iID_FORMATO_PAGO, iID_CLIENTE)
                VALUES (@id_venta, ISNULL(@fecha_vent, GETDATE()), @id_empleado, @id_formato_pago, @id_cliente);
            END

            -- El precio se toma del precio actual del producto al momento de la venta
            DECLARE @max_det INT =
                (SELECT ISNULL(MAX(iID_VENTA_DETALLE), 0) FROM TBL_VENTA_DETALLE WITH (UPDLOCK, HOLDLOCK));
            INSERT INTO TBL_VENTA_DETALLE (iID_VENTA_DETALLE, iID_VENTA, iID_PRODUCTO, siCANT_VENTA, dPRECIO_VENTA)
            SELECT @max_det + ROW_NUMBER() OVER (ORDER BY (SELECT NULL)),
                   @id_venta, D.ID_PRODUCTO, D.CANT_VENTA, P.iPRECIO_ACTUAL
            FROM @detalle D
            INNER JOIN TBL_PRODUCTOS P ON P.iID_PRODUCTO = D.ID_PRODUCTO;

            UPDATE TBL_VENTA
            SET dTOTAL = (SELECT SUM(siCANT_VENTA * dPRECIO_VENTA) FROM TBL_VENTA_DETALLE WHERE iID_VENTA = @id_venta)
            WHERE iID_VENTA = @id_venta;
        END
        ELSE IF @opciones = 3
        BEGIN
            DELETE FROM TBL_VENTA_DETALLE WHERE iID_VENTA = @id_venta;
            DELETE FROM TBL_VENTA         WHERE iID_VENTA = @id_venta;
        END
        ELSE
            RAISERROR ('Opción inválida', 16, 1);
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
