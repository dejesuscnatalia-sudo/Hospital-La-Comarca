using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_cliente (TBL_CLIENTE). Baja lógica (bESTADO).</summary>
    internal class clsCliente
    {
        private const string SP = "sp_crud_cliente";

        public int IdCliente { get; set; }
        public string Nombre { get; set; } = "";
        public string ApellidoP { get; set; }
        public string ApellidoM { get; set; }
        public string Rfc { get; set; } = "";
        public DateTime? FechaNacimiento { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string RazonSocial { get; set; }
        public string CodigoPostal { get; set; }

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_cliente", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_cliente", IdCliente);
            cn.AgregarParametro("@nombre", Nombre);
            cn.AgregarParametro("@apellido_p", ApellidoP);
            cn.AgregarParametro("@apellido_m", ApellidoM);
            cn.AgregarParametro("@rfc", Rfc);
            cn.AgregarParametro("@fecha_nac", FechaNacimiento);
            cn.AgregarParametro("@telefono", Telefono);
            cn.AgregarParametro("@correo", Correo);
            cn.AgregarParametro("@razon_social", RazonSocial);
            cn.AgregarParametro("@codigo_postal", CodigoPostal);
            return cn.Ejecutar();
        }

        public string DarDeBaja() => CambiarEstado(3);
        public string Reactivar() => CambiarEstado(4);

        private string CambiarEstado(int opcion)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", opcion);
            cn.AgregarParametro("@id_cliente", IdCliente);
            return cn.Ejecutar();
        }
    }
}
