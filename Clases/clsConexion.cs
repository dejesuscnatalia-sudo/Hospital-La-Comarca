using System.Data;
using Microsoft.Data.SqlClient;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>
    /// Igual que la clase de clase (Ejecutar / Consultar), pero:
    ///  - Acepta parámetros (SqlParameter) en lugar de concatenar texto: así un nombre
    ///    como O'Brien o "Licor de 'Agave'" ya no rompe la sentencia ni permite inyección SQL.
    ///  - Puede ejecutar procedimientos almacenados (CommandType.StoredProcedure).
    ///  - Puede enviar un DataTable como parámetro tipo tabla (para los maestro-detalle).
    ///  - Cierra la conexión aunque ocurra un error (using).
    /// </summary>
    internal class clsConexion
    {
        private string _sentencia;
        private CommandType _tipo = CommandType.Text;
        private readonly List<SqlParameter> _parametros = new List<SqlParameter>();

        public clsConexion()
        {
        }

        public clsConexion(string sentencia)
        {
            _sentencia = sentencia;
        }

        public clsConexion(string sentencia, CommandType tipo)
        {
            _sentencia = sentencia;
            _tipo = tipo;
        }

        public string Sentencia
        {
            get => _sentencia;
            set => _sentencia = value;
        }

        public CommandType Tipo
        {
            get => _tipo;
            set => _tipo = value;
        }

        /// <summary>Cadena distinta a clsGlobal.conexion (p.ej. "master" para restaurar). null = la normal.</summary>
        public string CadenaConexion { get; set; }

        /// <summary>Segundos de espera del comando. 0 = sin límite (respaldos y restauraciones).</summary>
        public int TiempoEspera { get; set; } = 30;

        /// <summary>Mensajes informativos del servidor (PRINT, avance de BACKUP/RESTORE, etc.).</summary>
        public List<string> Mensajes { get; } = new List<string>();

        /// <summary>Nombre de la base de datos configurada en clsGlobal.conexion.</summary>
        public static string NombreBaseDatos() =>
            new SqlConnectionStringBuilder(clsGlobal.conexion).InitialCatalog;

        /// <summary>Nombre del servidor configurado en clsGlobal.conexion.</summary>
        public static string NombreServidor() =>
            new SqlConnectionStringBuilder(clsGlobal.conexion).DataSource;

        /// <summary>Misma cadena pero apuntando a master (no se puede restaurar una BD estando conectado a ella).</summary>
        public static string CadenaMaster()
        {
            SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(clsGlobal.conexion)
            {
                InitialCatalog = "master",
                Pooling = false
            };
            return b.ConnectionString;
        }

        /// <summary>Agrega un parámetro. Si el valor es null se manda DBNull (NULL en SQL).</summary>
        public void AgregarParametro(string nombre, object valor)
        {
            _parametros.Add(new SqlParameter
            {
                ParameterName = nombre,
                Value = valor ?? DBNull.Value
            });
        }

        /// <summary>
        /// Agrega un DataTable como parámetro tipo tabla (READONLY en el SP).
        /// tipoSql es el nombre del tipo creado con CREATE TYPE, p.ej. "dbo.type_pedidos_detalle".
        /// Las columnas del DataTable deben ir en el MISMO ORDEN que en el CREATE TYPE.
        /// </summary>
        public void AgregarTabla(string nombre, string tipoSql, DataTable tabla)
        {
            _parametros.Add(new SqlParameter
            {
                ParameterName = nombre,
                SqlDbType = SqlDbType.Structured,
                TypeName = tipoSql,
                Value = tabla
            });
        }

        public void LimpiarParametros() => _parametros.Clear();

        public string Ejecutar()
        { // Guardar, Modificar y Eliminar
            Mensajes.Clear();
            using (SqlConnection conn = new SqlConnection(CadenaConexion ?? clsGlobal.conexion))
            using (SqlCommand cmd = CrearComando(conn))
            {
                conn.InfoMessage += (_, e) => Mensajes.Add(e.Message);
                conn.Open();
                try
                {
                    cmd.ExecuteNonQuery();
                }
                finally
                {
                    cmd.Parameters.Clear(); // permite volver a usar los SqlParameter
                }
            }
            return "Operación exitosa";
        }

        public DataSet Consultar()
        { // Consultas. Si el SP devuelve varios SELECT quedan como "Tabla", "Tabla1", ...
            DataSet datos = new DataSet();
            using (SqlConnection conn = new SqlConnection(CadenaConexion ?? clsGlobal.conexion))
            using (SqlCommand cmd = CrearComando(conn))
            using (SqlDataAdapter resp = new SqlDataAdapter(cmd))
            {
                try
                {
                    resp.Fill(datos, "Tabla");
                }
                finally
                {
                    cmd.Parameters.Clear();
                }
            }
            return datos;
        }

        /// <summary>Abre y cierra una conexión para comprobar que la cadena funciona.</summary>
        public static void ProbarConexion()
        {
            using (SqlConnection conn = new SqlConnection(clsGlobal.conexion))
            {
                conn.Open();
            }
        }

        private SqlCommand CrearComando(SqlConnection conn)
        {
            SqlCommand cmd = new SqlCommand(_sentencia, conn)
            {
                CommandType = _tipo,
                CommandTimeout = TiempoEspera
            };
            foreach (SqlParameter p in _parametros)
                cmd.Parameters.Add(p);
            return cmd;
        }
    }
}
