# Licorería El Maguey — Formularios en C# + Avalonia

## Cómo correrlo

1. En SQL Server ejecuta `SQL/PRODUCTO_TERMINAL_corregido.sql` (crea la BD, tablas, tipos tabla y procedimientos).
2. Ajusta la cadena de conexión en `Clases/clsGlobal.cs`.
3. En la carpeta del proyecto:
   ```
   dotnet restore
   dotnet run
   ```
   Requiere .NET 8 SDK. Usa Avalonia 11.3 y Microsoft.Data.SqlClient.
4. En el menú usa **Probar conexión** primero. Orden sugerido para capturar datos:
   Formatos de pago → Proveedores → Marcas → Clasificaciones → Tipos → Productos → Puestos → Empleados → Clientes → Pedidos / Ventas.

## Cumplimiento del documento "Producto Terminal BD II"

| Punto | Estado | Dónde |
|---|---|---|
| 4.3 Maestro-Detalle | ✅ | Pedidos/TBL_PEDIDOS_DETALLE y Ventas/TBL_VENTA_DETALLE, capturados en un mismo formulario (`frmPedidos`, `frmVentas`) |
| 4.4 PK, FK, UNIQUE, NOT NULL, CHECK, DEFAULT | ✅ | Tu script (todas presentes) |
| 4.6 SP con transacción, COMMIT, ROLLBACK y control de errores | ✅ | Todos los `sp_crud_*` (`BEGIN TRY / BEGIN TRANSACTION / COMMIT / CATCH / ROLLBACK / THROW`) |
| 4.9 Respaldo completo y restauración **integrados en la aplicación** | ✅ | Menú → *Respaldo y restauración* (`frmRespaldo`, `clsRespaldo`) |
| 4.9 Evidencias del proceso y resultados | ✅ | Bitácora con los mensajes del servidor + historial de respaldos y de restauraciones (leído de `msdb`) para tus capturas |
| 4.10 Altas, bajas, modificaciones y consultas | ✅ | Un formulario por entidad; bajas físicas en catálogos y lógicas en productos, empleados y clientes |
| 4.5 Mínimo 3 funciones | ⏳ Pendiente (tuyo) | — |
| 4.7 Mínimo 3 vistas | ⏳ Pendiente (tuyo) | — |
| 4.8 Mínimo 2 triggers | ⏳ Pendiente (tuyo) | — |
| 4.1 / 4.2 Requerimientos, MER, diccionario, normalización 1FN–3FN | ⏳ Pendiente (documento técnico) | — |
| 5.1 Documento técnico / 5.4 Capturas | ⏳ Pendiente | La app ya genera la evidencia de respaldo/restauración |

Cuando agregues vistas o funciones, la forma de mostrarlas en la app es la misma que en los
historiales de respaldo: una clase con un método que haga `SELECT * FROM vwTuVista` mediante
`clsConexion` y un `DataGrid` llenado con `clsUtilerias.LlenarGrid`.

## Respaldo y restauración

- **Crear respaldo completo**: ejecuta
  `BACKUP DATABASE LICORERIA_EL_MAGUEY TO DISK = '<carpeta>\LICORERIA_EL_MAGUEY_aaaammdd_hhmmss.bak' WITH INIT, CHECKSUM`.
  La carpeta se precarga con la carpeta de respaldos predeterminada de la instancia.
- **Verificar respaldo**: `RESTORE VERIFYONLY` (comprueba el archivo sin restaurarlo).
- **Restaurar**: primero lee el archivo con `RESTORE HEADERONLY` y te muestra de qué base y fecha es;
  luego, conectado a `master`: `SET SINGLE_USER WITH ROLLBACK IMMEDIATE` → `RESTORE DATABASE ... WITH REPLACE`
  → `SET MULTI_USER` (también si la restauración falla).
- Las rutas son **del equipo donde corre SQL Server**. "Examinar..." solo sirve si el servidor está en tu misma PC.
- La cuenta del servicio de SQL Server necesita permiso de escritura en la carpeta (si no, error 3201).
  Para restaurar, el usuario de la conexión debe ser `sysadmin` o `dbcreator`.
- Prueba sugerida para la evidencia: respaldar → borrar o modificar un registro → restaurar → mostrar que el registro volvió.

## Estructura

```
Clases/
  clsGlobal.cs        Cadena de conexión
  clsConexion.cs      Ejecutar() / Consultar() con parámetros, SP y tipos tabla
  clsUtilerias.cs     Llenar DataGrid (con mensaje "Sin ..."), combos, mensajes
  clsRespaldo.cs      BACKUP / RESTORE VERIFYONLY / RESTORE / historial (msdb)
  clsClasificacion.cs → sp_crud_clasificacion
  clsTipos.cs         → sp_crud_tipos
  clsPuestos.cs       → sp_crud_puestos
  clsFormaPago.cs     → sp_crud_form_pago
  clsProveedor.cs     → sp_crud_proveedor
  clsMarca.cs         → sp_crud_marca
  clsProductos.cs     → sp_crud_productos
  clsEmpleado.cs      → sp_crud_empleado
  clsCliente.cs       → sp_crud_cliente   (nuevo)
  clsPedidos.cs       → sp_crud_pedidos   (maestro-detalle, DataTable → dbo.type_pedidos_detalle)
  clsVentas.cs        → sp_crud_ventas    (maestro-detalle, DataTable → dbo.type_venta_detalle)
Formularios/
  MainWindow          Menú general
  frm*.axaml(.cs)     Un formulario por tabla
```

Cada clase de `Clases/` controla un solo procedimiento almacenado: tiene una propiedad por
parámetro y los métodos `Consultar` (opción 1), `Guardar` (opción 2), `Eliminar` / `DarDeBaja` (opción 3)
y `Reactivar` (opción 4). Los formularios no tienen SQL: solo llenan las propiedades y llaman a esos métodos.

## Consultas parametrizadas

`clsConexion` ya no concatena texto: todos los valores viajan como `SqlParameter`
(`AgregarParametro("@nombre", valor)`). Un nombre como `O'Brien` se guarda tal cual,
sin romper la sentencia y sin riesgo de inyección SQL. `null` se manda como `NULL`.

## Maestro-detalle

En **Pedidos** y **Ventas** el encabezado y los productos se capturan en la misma pantalla:

1. Llenas el encabezado (proveedor/cliente, fechas…).
2. Eliges producto + cantidad (+ costo en pedidos) y das **Agregar**. Cada renglón se va al
   `DataTable` `Detalle` de la clase (si repites un producto, suma la cantidad).
3. **Guardar** manda encabezado + `DataTable` completo al SP en una sola llamada
   (`SqlDbType.Structured`). El SP lo guarda todo en una transacción.

El `DataTable` tiene columnas extra para mostrar (nombre, subtotal); antes de enviarse se copia
solo con las columnas del `CREATE TYPE` y **en el mismo orden**, porque SQL Server las empata por posición.

## "Sin productos / ventas / pedidos"

`clsUtilerias.LlenarGrid` oculta el DataGrid y muestra el texto ("Sin productos", "Sin ventas",
"Sin pedidos", "Sin productos en la venta", etc.) solo cuando la tabla consultada viene vacía.

## Cambios al script original (necesarios para que corra)

| Problema en el original | Corrección |
|---|---|
| Las columnas se crean con prefijo (`iID_TYPE`) pero FK, CHECK y SP usan `ID_TYPE` | Todo usa los nombres con prefijo |
| `REATE PROCEDURE`, `REASERROR`, `iiID_VENTA` | Corregidos |
| `RAISERROR(..., 1, 1)`: severidad 1 no entra al CATCH | Severidad 16 |
| Varios CATCH sin `THROW`: el error se "traga" y C# cree que todo salió bien | `IF @@TRANCOUNT > 0 ROLLBACK; THROW;` en todos |
| Opción 1 de varios SP solo filtraba por id | `@id = 0` devuelve todos (para llenar listas y combos) |
| Detalle: se insertaba el ID nulo del DataTable y faltaba `iID_PRODUCTO` | IDs con `MAX + ROW_NUMBER()` y se inserta el producto |
| `TBL_VENTA.iID_CLIENTE` es NOT NULL pero el SP no lo recibía | `sp_crud_ventas` recibe `@id_cliente` |
| `iPRECIO_ACTUAL` es NOT NULL sin DEFAULT y el SP no lo recibía | `sp_crud_productos` recibe `@precio_actual` y `@stock` |
| `TBL_CLIENTE`: DEFAULT y UNIQUE ... WHERE a nivel tabla (sintaxis inválida); CHECK de edad usaba `FECHA_NACIMIENTO` | DEFAULT en la columna, índice UNIQUE filtrado, CHECK sobre `daFECHA_NAC` |
| `iNOMBRE_FORMATO` era texto con prefijo de entero | `vNOMBRE_FORMATO` |
| No había SP de clientes | Nuevo `sp_crud_cliente` (con baja lógica) |
| Correo/CLABE vacíos (`''`) chocaban con los índices UNIQUE y el CHECK | El SP convierte `''` en `NULL` |
| Totales vacíos | Los SP calculan `iTOTAL_LIQUIDAR` y `dTOTAL`; la venta toma el precio actual del producto |

Los consultas de opción 1 ahora traen también el nombre de los catálogos relacionados
(JOIN) para mostrarlos en las listas.

### Lo que se agregó sobre tu SQL (revísalo)

No se crearon funciones, vistas ni triggers. Lo único que no venía en tu script son cambios que la app
necesita para poder guardar: `sp_crud_cliente` (nuevo), `@id_cliente` en `sp_crud_ventas`,
`@precio_actual` / `@stock` en `sp_crud_productos`, y los JOIN en la opción 1 para mostrar nombres.
Si prefieres resolverlo de otra forma, ajusta esos SP y la clase correspondiente en `Clases/`.

## Otros pendientes

- Triggers de inventario: al vender todavía no se descuenta stock (el formulario de ventas sí valida contra el stock actual).
- `TBL_SUELDOS_HIST` no tiene procedimiento ni formulario.
