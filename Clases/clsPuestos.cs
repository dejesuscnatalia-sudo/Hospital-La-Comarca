using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_puestos (TBL_PUESTOS_TRABAJO).</summary>
    internal class clsPuestos
    {
        private const string SP = "sp_crud_puestos";

        public int IdPuesto { get; set; }
        public string Nombre { get; set; } = "";

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_puesto", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_puesto", IdPuesto);
            cn.AgregarParametro("@nombre_puesto", Nombre);
            return cn.Ejecutar();
        }

        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_puesto", IdPuesto);
            return cn.Ejecutar();
        }
    }
}
