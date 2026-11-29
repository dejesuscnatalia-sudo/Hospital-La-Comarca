using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_form_pago (TBL_FORMATO_PAGO).</summary>
    internal class clsFormaPago
    {
        private const string SP = "sp_crud_form_pago";

        public int IdFormatoPago { get; set; }
        public string Nombre { get; set; } = "";

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_pago", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_pago", IdFormatoPago);
            cn.AgregarParametro("@nombre_formato", Nombre);
            return cn.Ejecutar();
        }

        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_pago", IdFormatoPago);
            return cn.Ejecutar();
        }
    }
}
