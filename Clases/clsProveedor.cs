using System.Data;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Controla sp_crud_proveedor (TBL_PROVEEDOR).</summary>
    internal class clsProveedor
    {
        private const string SP = "sp_crud_proveedor";

        public int IdProveedor { get; set; }
        public string NombreEmpresa { get; set; } = "";
        public string NombreAgente { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Correo { get; set; }          // opcional (NULL)
        public string CuentaClabe { get; set; }     // opcional (NULL)
        public int IdFormatoPago { get; set; }

        public DataTable Consultar(int id = 0)
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 1);
            cn.AgregarParametro("@id_proveedor", id);
            return cn.Consultar().Tables["Tabla"];
        }

        public string Guardar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 2);
            cn.AgregarParametro("@id_proveedor", IdProveedor);
            cn.AgregarParametro("@name_empresa", NombreEmpresa);
            cn.AgregarParametro("@name_agent_vent", NombreAgente);
            cn.AgregarParametro("@num_telefono", Telefono);
            cn.AgregarParametro("@correo_empresa", Correo);
            cn.AgregarParametro("@cuenta_clabe", CuentaClabe);
            cn.AgregarParametro("@id_formato_pago", IdFormatoPago);
            return cn.Ejecutar();
        }

        public string Eliminar()
        {
            clsConexion cn = new clsConexion(SP, CommandType.StoredProcedure);
            cn.AgregarParametro("@opciones", 3);
            cn.AgregarParametro("@id_proveedor", IdProveedor);
            return cn.Ejecutar();
        }
    }
}
