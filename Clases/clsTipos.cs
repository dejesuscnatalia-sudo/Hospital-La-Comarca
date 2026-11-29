using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_tipos (TBL_TIPOS_ALCOHOLES).</summary>
    internal class clsTipos
    {
        private const string SP = "sp_crud_tipos";

        public int IdTipo { get; set; }
        public string Nombre { get; set; } = "";
        public int IdClasificacion { get; set; }

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_type", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_type", IdTipo);
            cn.AgregarParametro("@name_type", Nombre);
            cn.AgregarParametro("@id_clasificacion", IdClasificacion);
            return cn.Ejecutar();
        }

        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_type", IdTipo);
            return cn.Ejecutar();
        }
    }
}
