using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_productos (TBL_PRODUCTOS). Baja lógica (bESTADO).</summary>
    internal class clsProductos
    {
        private const string SP = "sp_crud_productos";

        public int IdProducto { get; set; }
        public string NombreBotella { get; set; } = "";
        public int IdTipo { get; set; }
        public int IdMarca { get; set; }
        public decimal GradoAlcohol { get; set; }
        public int PresentacionMl { get; set; }
        public short? Anio { get; set; }
        public string Region { get; set; }
        public string Pais { get; set; }
        public int PrecioActual { get; set; }
        public int? Stock { get; set; }   // null = no modificar (en alta el SP pone 5)

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_producto", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_producto", IdProducto);
            cn.AgregarParametro("@name_botella", NombreBotella);
            cn.AgregarParametro("@id_type", IdTipo);
            cn.AgregarParametro("@id_marca", IdMarca);
            cn.AgregarParametro("@grado_alcohol", GradoAlcohol);
            cn.AgregarParametro("@presentacion_ml", PresentacionMl);
            cn.AgregarParametro("@anio", Anio);
            cn.AgregarParametro("@region", Region);
            cn.AgregarParametro("@pais", Pais);
            cn.AgregarParametro("@precio_actual", PrecioActual);
            cn.AgregarParametro("@stock", Stock);
            return cn.Ejecutar();
        }

        /// <summary>Opción 3: bESTADO = 0.</summary>
        public string DarDeBaja() => CambiarEstado(3);

        /// <summary>Opción 4: bESTADO = 1.</summary>
        public string Reactivar() => CambiarEstado(4);

        private string CambiarEstado(int opcion)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", opcion);
            cn.AgregarParametro("@id_producto", IdProducto);
            return cn.Ejecutar();
        }
    }
}
