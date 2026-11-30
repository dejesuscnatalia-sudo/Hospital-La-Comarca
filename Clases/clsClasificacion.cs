using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_clasificacion (TBL_CLASIFICACION_ALCOHOLES).</summary>
    internal class clsClasificacion
    {
        private const string SP = "sp_crud_clasificacion";

        public int IdClasificacion { get; set; }
        public string Nombre { get; set; } = "";

        /// <summary>Opción 1. id = 0 trae todas.</summary>
        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_clasificacion", id);
            return cn.Consultar().Tables["Tabla"];
        }

        /// <summary>Opción 2. Si IdClasificacion existe actualiza, si no inserta.</summary>
        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_clasificacion", IdClasificacion);
            cn.AgregarParametro("@name_clasificacion", Nombre);
            return cn.Ejecutar();
        }

        /// <summary>Opción 3.</summary>
        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_clasificacion", IdClasificacion);
            return cn.Ejecutar();
        }
    }
}
