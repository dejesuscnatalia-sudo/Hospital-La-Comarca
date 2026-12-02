using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>
    /// Controla sp_crud_pedidos (maestro TBL_PEDIDOS + detalle TBL_PEDIDOS_DETALLE).
    /// El detalle se arma en un DataTable y se manda completo al SP como dbo.type_pedidos_detalle.
    /// </summary>
    internal class clsPedidos
    {
        private const string SP = "sp_crud_pedidos";
        private const string TIPO_DETALLE = "dbo.type_pedidos_detalle";

        // Columnas que se mandan al SP: MISMO ORDEN que CREATE TYPE dbo.type_pedidos_detalle
        private static readonly string[] COLUMNAS_SP =
            { "ID_PEDIDOS_DETALLE", "ID_PRODUCTO", "CANT_PEDIDO", "COSTO_COMPRA" };

        // ---- Maestro
        public int IdPedido { get; set; }
        public int IdProveedor { get; set; }
        public DateTime? FechaPedido { get; set; }
        public DateTime? FechaLiquidacion { get; set; }
        public DateTime? FechaLlegada { get; set; }

        // ---- Detalle
        public DataTable Detalle { get; } = CrearTablaDetalle();

        public static DataTable CrearTablaDetalle()
        {
            DataTable dt = new DataTable("DetallePedido");
            dt.Columns.Add("ID_PEDIDOS_DETALLE", typeof(int));
            dt.Columns.Add("ID_PRODUCTO", typeof(int));
            dt.Columns.Add("CANT_PEDIDO", typeof(int));
            dt.Columns.Add("COSTO_COMPRA", typeof(decimal));
            // Solo para mostrar en pantalla (no se mandan al SP)
            dt.Columns.Add("PRODUCTO", typeof(string));
            dt.Columns.Add("SUBTOTAL", typeof(decimal), "CANT_PEDIDO * COSTO_COMPRA");
            return dt;
        }

        /// <summary>Agrega un renglón. Si el producto ya está, suma la cantidad y actualiza el costo.</summary>
        public void AgregarProducto(int idProducto, string nombre, int cantidad, decimal costo)
        {
            foreach (DataRow r in Detalle.Rows)
            {
                if ((int)r["ID_PRODUCTO"] == idProducto)
                {
                    r["CANT_PEDIDO"] = (int)r["CANT_PEDIDO"] + cantidad;
                    r["COSTO_COMPRA"] = costo;
                    return;
                }
            }
            Detalle.Rows.Add(DBNull.Value, idProducto, cantidad, costo, nombre);
        }

        public void QuitarProducto(DataRow fila) => Detalle.Rows.Remove(fila);

        public decimal Total => Detalle.Rows.Cast<DataRow>().Sum(r => (decimal)r["SUBTOTAL"]);

        public void Limpiar()
        {
            IdPedido = 0;
            IdProveedor = 0;
            FechaPedido = DateTime.Today;
            FechaLiquidacion = null;
            FechaLlegada = null;
            Detalle.Clear();
        }

        /// <summary>Opción 1 con id 0: lista de todos los pedidos (solo encabezados).</summary>
        public DataTable Consultar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_pedido", 0);
            DataTable dt = cn.Consultar().Tables["Tabla"];

            // bINVENTARIO_APLICADO (03_Triggers.sql) se muestra como texto legible
            dt.Columns.Add("RECIBIDO", typeof(string));
            foreach (DataRow r in dt.Rows)
                r["RECIBIDO"] = dt.Columns.Contains("bINVENTARIO_APLICADO") && r["bINVENTARIO_APLICADO"] is bool b && b
                    ? "Sí" : "Pendiente";
            return dt;
        }

        /// <summary>Opción 1 con id: carga el encabezado en las propiedades y el detalle en Detalle.</summary>
        public void Cargar(int id)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_pedido", id);
            DataSet ds = cn.Consultar();

            DataTable encabezado = ds.Tables["Tabla"];
            if (encabezado.Rows.Count == 0)
                throw new Exception("El pedido " + id + " no existe.");

            DataRow p = encabezado.Rows[0];
            IdPedido = Convert.ToInt32(p["iID_PEDIDO"]);
            IdProveedor = Convert.ToInt32(p["iID_PROVEEDOR"]);
            FechaPedido = clsUtilerias.Fecha(p["dtFECHA_PEDIDO"]);
            FechaLiquidacion = clsUtilerias.Fecha(p["dtFECHA_LIQUIDACION"]);
            FechaLlegada = clsUtilerias.Fecha(p["dtFECHA_LLEGADAPED"]);

            Detalle.Clear();
            foreach (DataRow d in ds.Tables["Tabla1"].Rows)
            {
                Detalle.Rows.Add(d["iID_PEDIDOS_DETALLE"], d["iID_PRODUCTO"], d["iCANT_PEDIDO"],
                                 d["dCOSTO_COMPRA"], d["vNAME_BOTELLA"]);
            }
        }

        /// <summary>Opción 2: inserta o actualiza el pedido junto con TODO su detalle (una sola transacción en el SP).</summary>
        public string Guardar()
        {
            if (Detalle.Rows.Count == 0)
                throw new Exception("Agrega al menos un producto al pedido.");

            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_pedido", IdPedido);
            cn.AgregarParametro("@fecha_pedido", FechaPedido);
            cn.AgregarParametro("@id_proveedor", IdProveedor);
            cn.AgregarParametro("@fecha_liquidacion", FechaLiquidacion);
            cn.AgregarParametro("@fecha_llegadaped", FechaLlegada);
            // Copia del DataTable solo con las columnas del tipo tabla, en su orden
            cn.AgregarTabla("@detalle", TIPO_DETALLE, Detalle.DefaultView.ToTable(false, COLUMNAS_SP));
            return cn.Ejecutar();
        }

        /// <summary>
        /// sp_recibir_pedido: suma el detalle del pedido al inventario y lo marca como recibido,
        /// todo en una transacción (COMMIT / ROLLBACK en el servidor).
        /// </summary>
        public string Recibir(DateTime? fechaLlegada)
        {
            clsConexion cn = new clsConexion("sp_recibir_pedido", CommandType.StoredProcedure);
            cn.AgregarParametro("@id_pedido", IdPedido);
            cn.AgregarParametro("@fecha_llegada", fechaLlegada);
            cn.Ejecutar();
            return $"Pedido {IdPedido} recibido. El inventario se actualizó.";
        }

        /// <summary>Opción 3: borra detalle y encabezado.</summary>
        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_pedido", IdPedido);
            return cn.Ejecutar();
        }
    }
}
