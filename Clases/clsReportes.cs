using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>
    /// Consulta las vistas, la función de estadísticas y las tablas de auditoría
    /// (scripts 01_Funciones, 02_Vistas y 03_Triggers). Solo lectura.
    /// </summary>
    internal class clsReportes
    {
        /// <summary>Un reporte disponible: nombre visible, sentencia y si usa el rango de fechas.</summary>
        internal class Reporte
        {
            public string Nombre { get; init; }
            public string Sentencia { get; init; }
            public bool UsaFechas { get; init; }
            public string ColumnaTotal { get; init; }   // columna que se suma para el pie del reporte
            public override string ToString() => Nombre;
        }

        public static readonly Reporte[] Disponibles =
        {
            new Reporte
            {
                Nombre = "Resumen de ventas", //(vw_resumen_ventas)
                Sentencia = "SELECT * FROM dbo.vw_resumen_ventas " +
                            "WHERE FECHA >= @inicio AND FECHA < DATEADD(DAY, 1, @fin) ORDER BY FECHA;",
                UsaFechas = true,
                ColumnaTotal = "TOTAL"
            },
            new Reporte
            {
                Nombre = "Detalle de ventas",//(vw_detalle_ventas)
                Sentencia = "SELECT * FROM dbo.vw_detalle_ventas " +
                            "WHERE FECHA >= @inicio AND FECHA < DATEADD(DAY, 1, @fin) ORDER BY FOLIO, PRODUCTO;",
                UsaFechas = true,
                ColumnaTotal = "IMPORTE"
            },
            new Reporte
            {
                Nombre = "Productos más vendidos",//(fn_productos_mas_vendidos)
                Sentencia = "SELECT * FROM dbo.fn_productos_mas_vendidos(@inicio, @fin) ORDER BY POSICION, PRODUCTO;",
                UsaFechas = true,
                ColumnaTotal = "IMPORTE_VENDIDO"
            },
            new Reporte
            {
                Nombre = "Inventario",//(vw_inventario_productos)
                Sentencia = "SELECT * FROM dbo.vw_inventario_productos ORDER BY ESTADO_STOCK, PRODUCTO;",
                ColumnaTotal = "VALOR_INVENTARIO"
            },
            new Reporte
            {
                Nombre = "Ventas por empleado",//(vw_ventas_por_empleado)
                Sentencia = "SELECT * FROM dbo.vw_ventas_por_empleado ORDER BY TOTAL_VENDIDO DESC;",
                ColumnaTotal = "TOTAL_VENDIDO"
            },
            new Reporte
            {
                Nombre = "Clientes frecuentes",//(vw_clientes_frecuentes)
                Sentencia = "SELECT * FROM dbo.vw_clientes_frecuentes ORDER BY TOTAL_ACUMULADO DESC;",
                ColumnaTotal = "TOTAL_ACUMULADO"
            },
            new Reporte
            {
                Nombre = "Auditoría de precios",//(trigger)
                Sentencia = "SELECT A.iID_AUDITORIA AS FOLIO, P.vNAME_BOTELLA AS PRODUCTO, " +
                            "A.iPRECIO_ANTERIOR AS PRECIO_ANTERIOR, A.iPRECIO_NUEVO AS PRECIO_NUEVO, " +
                            "A.dtFECHA_CAMBIO AS FECHA, A.vUSUARIO AS USUARIO " +
                            "FROM dbo.TBL_AUDITORIA_PRECIOS A " +
                            "INNER JOIN dbo.TBL_PRODUCTOS P ON P.iID_PRODUCTO = A.iID_PRODUCTO " +
                            "WHERE A.dtFECHA_CAMBIO >= @inicio AND A.dtFECHA_CAMBIO < DATEADD(DAY, 1, @fin) " +
                            "ORDER BY A.iID_AUDITORIA DESC;",
                UsaFechas = true
            },
            new Reporte
            {
                Nombre = "Ventas canceladas",//(trigger)
                Sentencia = "SELECT iID_AUDITORIA AS FOLIO_AUDITORIA, iID_VENTA AS FOLIO_VENTA, " +
                            "dtFECHA_VENTA AS FECHA_VENTA, dTOTAL AS TOTAL, " +
                            "dtFECHA_CANCELA AS FECHA_CANCELACION, vUSUARIO AS USUARIO " +
                            "FROM dbo.TBL_AUDITORIA_VENTAS " +
                            "WHERE dtFECHA_CANCELA >= @inicio AND dtFECHA_CANCELA < DATEADD(DAY, 1, @fin) " +
                            "ORDER BY iID_AUDITORIA DESC;",
                UsaFechas = true,
                ColumnaTotal = "TOTAL"
            }
        };

        public DataTable Consultar(Reporte reporte, DateTime inicio, DateTime fin)
        {
            clsConexion cn = new clsConexion(reporte.Sentencia);
            if (reporte.UsaFechas)
            {
                cn.AgregarParametro("@inicio", inicio.Date);
                cn.AgregarParametro("@fin", fin.Date);
            }
            return cn.Consultar().Tables["Tabla"];
        }

        /// <summary>Suma de la columna indicada (0 si no existe o no hay renglones).</summary>
        public static decimal Total(DataTable dt, string columna)
        {
            if (string.IsNullOrEmpty(columna) || !dt.Columns.Contains(columna)) return 0;
            return dt.Rows.Cast<DataRow>()
                     .Where(r => r[columna] != DBNull.Value)
                     .Sum(r => Convert.ToDecimal(r[columna]));
        }
    }
}
