using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_empleado (TBL_EMPLEADO). Baja lógica (bESTADO + daFECHA_BAJA).</summary>
    internal class clsEmpleado
    {
        private const string SP = "sp_crud_empleado";

        public int IdEmpleado { get; set; }
        public string Nombre { get; set; } = "";
        public string ApPaterno { get; set; } = "";
        public string ApMaterno { get; set; }
        public string Curp { get; set; } = "";
        public string Rfc { get; set; } = "";
        public short DiaDescanso { get; set; }   // 1 = Lunes ... 7 = Domingo
        public string Telefono { get; set; }
        public int IdPuesto { get; set; }

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_empleado", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_empleado", IdEmpleado);
            cn.AgregarParametro("@nombre", Nombre);
            cn.AgregarParametro("@ap_pat", ApPaterno);
            cn.AgregarParametro("@ap_mat", ApMaterno);
            cn.AgregarParametro("@curp", Curp);
            cn.AgregarParametro("@rfc", Rfc);
            cn.AgregarParametro("@descanso_day", DiaDescanso);
            cn.AgregarParametro("@telefono", Telefono);
            cn.AgregarParametro("@id_puesto", IdPuesto);
            return cn.Ejecutar();
        }

        public string DarDeBaja() => CambiarEstado(3);
        public string Reactivar() => CambiarEstado(4);

        private string CambiarEstado(int opcion)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", opcion);
            cn.AgregarParametro("@id_empleado", IdEmpleado);
            return cn.Ejecutar();
        }
    }
}
