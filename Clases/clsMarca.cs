using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_marca (TBL_MARCA).</summary>
    internal class clsMarca
    {
        private const string SP = "sp_crud_marca";

        public int IdMarca { get; set; }
        public string Nombre { get; set; } = "";
        public int IdProveedor { get; set; }

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_marca", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_marca", IdMarca);
            cn.AgregarParametro("@nombre_marca", Nombre);
            cn.AgregarParametro("@id_proveedor", IdProveedor);
            return cn.Ejecutar();
        }

        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_marca", IdMarca);
            return cn.Ejecutar();
        }
    }
}
