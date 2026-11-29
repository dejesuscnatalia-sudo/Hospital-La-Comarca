using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>
    /// Controla sp_crud_ventas (maestro TBL_VENTA + detalle TBL_VENTA_DETALLE).
    /// El detalle se arma en un DataTable y se manda completo al SP como dbo.type_venta_detalle.
    /// El precio y el total los calcula el SP con el precio actual de cada producto.
    /// </summary>
    internal class clsVentas
    {
        private const string SP = "sp_crud_ventas";
        private const string TIPO_DETALLE = "dbo.type_venta_detalle";

        // Columnas que se mandan al SP: MISMO ORDEN que CREATE TYPE dbo.type_venta_detalle
        private static readonly string[] COLUMNAS_SP = { "ID_VENTA_DETALLE", "ID_PRODUCTO", "CANT_VENTA" };

        // ---- Maestro
        public int IdVenta { get; set; }
        public DateTime? FechaVenta { get; set; }
        public int IdEmpleado { get; set; }
        public int IdFormatoPago { get; set; }
        public int IdCliente { get; set; }

        // ---- Detalle
        public DataTable Detalle { get; } = CrearTablaDetalle();

        public static DataTable CrearTablaDetalle()
        {
            DataTable dt = new DataTable("DetalleVenta");
            dt.Columns.Add("ID_VENTA_DETALLE", typeof(int));
            dt.Columns.Add("ID_PRODUCTO", typeof(int));
            dt.Columns.Add("CANT_VENTA", typeof(short));     // SMALLINT
            // Solo para mostrar en pantalla (no se mandan al SP)
            dt.Columns.Add("PRODUCTO", typeof(string));
            dt.Columns.Add("PRECIO", typeof(decimal));
            dt.Columns.Add("SUBTOTAL", typeof(decimal), "CANT_VENTA * PRECIO");
            return dt;
        }

        /// <summary>Cantidad que ya está en el detalle para ese producto (para validar stock).</summary>
        public int CantidadEnDetalle(int idProducto) =>
            Detalle.Rows.Cast<DataRow>()
                   .Where(r => (int)r["ID_PRODUCTO"] == idProducto)
                   .Sum(r => (int)(short)r["CANT_VENTA"]);

        public void AgregarProducto(int idProducto, string nombre, short cantidad, decimal precio)
        {
            foreach (DataRow r in Detalle.Rows)
            {
                if ((int)r["ID_PRODUCTO"] == idProducto)
                {
                    r["CANT_VENTA"] = (short)((short)r["CANT_VENTA"] + cantidad);
                    return;
                }
            }
            Detalle.Rows.Add(DBNull.Value, idProducto, cantidad, nombre, precio);
        }

        public void QuitarProducto(DataRow fila) => Detalle.Rows.Remove(fila);

        public decimal Total => Detalle.Rows.Cast<DataRow>().Sum(r => (decimal)r["SUBTOTAL"]);

        public void Limpiar()
        {
            IdVenta = 0;
            FechaVenta = null;
            IdEmpleado = 0;
            IdFormatoPago = 0;
            IdCliente = 0;
            Detalle.Clear();
        }

        /// <summary>Opción 1 con id 0: lista de todas las ventas (solo encabezados).</summary>
        public DataTable Consultar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_venta", 0);
            return cn.Consultar().Tables["Tabla"];
        }

        /// <summary>Opción 1 con id: carga encabezado y detalle.</summary>
        public void Cargar(int id)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_venta", id);
            DataSet ds = cn.Consultar();

            DataTable encabezado = ds.Tables["Tabla"];
            if (encabezado.Rows.Count == 0)
                throw new Exception("La venta " + id + " no existe.");

            DataRow v = encabezado.Rows[0];
            IdVenta = Convert.ToInt32(v["iID_VENTA"]);
            FechaVenta = clsUtilerias.Fecha(v["dtFECHA_VENT"]);
            IdEmpleado = Convert.ToInt32(v["iID_EMPLEADO"]);
            IdFormatoPago = Convert.ToInt32(v["iID_FORMATO_PAGO"]);
            IdCliente = Convert.ToInt32(v["iID_CLIENTE"]);

            Detalle.Clear();
            foreach (DataRow d in ds.Tables["Tabla1"].Rows)
            {
                Detalle.Rows.Add(d["iID_VENTA_DETALLE"], d["iID_PRODUCTO"], d["siCANT_VENTA"],
                                 d["vNAME_BOTELLA"], d["dPRECIO_VENTA"] is DBNull ? 0m : d["dPRECIO_VENTA"]);
            }
        }

        public string Guardar()
        {
            if (Detalle.Rows.Count == 0)
                throw new Exception("Agrega al menos un producto a la venta.");

            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_venta", IdVenta);
            cn.AgregarParametro("@fecha_vent", FechaVenta);
            cn.AgregarParametro("@id_empleado", IdEmpleado);
            cn.AgregarParametro("@id_formato_pago", IdFormatoPago);
            cn.AgregarParametro("@id_cliente", IdCliente);
            cn.AgregarTabla("@detalle", TIPO_DETALLE, Detalle.DefaultView.ToTable(false, COLUMNAS_SP));
            return cn.Ejecutar();
        }

        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_venta", IdVenta);
            return cn.Ejecutar();
        }
    }
}
