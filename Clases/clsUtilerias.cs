using System.Data;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.Data.SqlClient;

namespace LicoreriaElMaguey.Clases
{
    /// <summary>Elemento para ComboBox: guarda el ID y muestra el texto.</summary>
    internal class clsItem
    {
        public int Id { get; set; }
        public string Texto { get; set; }
        public DataRow Fila { get; set; }
        public override string ToString() => Texto;
    }

    /// <summary>Funciones de apoyo que usan todos los formularios.</summary>
    internal static class clsUtilerias
    {
        // ------------------------------------------------------------------ LISTAS

        /// <summary>
        /// Llena un DataGrid con un DataTable mostrando solo las columnas indicadas.
        /// Si la tabla viene vacía, oculta el grid y muestra lblVacio ("Sin productos", etc.).
        /// </summary>
        public static void LlenarGrid(DataGrid grid, TextBlock lblVacio, DataTable dt,
                                      params (string columna, string titulo)[] columnas)
        {
            grid.AutoGenerateColumns = false;
            grid.IsReadOnly = true;
            grid.SelectionMode = DataGridSelectionMode.Single;
            grid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
            grid.Columns.Clear();

            foreach (var (columna, titulo) in columnas)
            {
                if (!dt.Columns.Contains(columna)) continue;
                string nombre = columna; // copia local para la lambda

                grid.Columns.Add(new DataGridTemplateColumn
                {
                    Header = titulo,
                    CellTemplate = new FuncDataTemplate<object>((_, _) =>
                    {
                        TextBlock celda = new TextBlock
                        {
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(8, 0)
                        };
                        // Se enlaza al DataRow de la fila; se reevalúa si el grid recicla la fila
                        celda.Bind(TextBlock.TextProperty, new Binding
                        {
                            Converter = new FuncValueConverter<object, string>(fila =>
                                fila is DataRow r && r.RowState != DataRowState.Detached
                                    ? Formatear(r[nombre])
                                    : "")
                        });
                        return celda;
                    })
                });
            }

            bool hayDatos = dt.Rows.Count > 0;
            grid.ItemsSource = hayDatos ? dt.Rows.Cast<DataRow>().ToList() : null;
            grid.IsVisible = hayDatos;
            lblVacio.IsVisible = !hayDatos;
        }

        public static string Formatear(object valor)
        {
            switch (valor)
            {
                case null:
                case DBNull:
                    return "";
                case DateTime f:
                    return f.TimeOfDay == TimeSpan.Zero ? f.ToString("dd/MM/yyyy") : f.ToString("dd/MM/yyyy HH:mm");
                case bool b:
                    return b ? "Activo" : "Baja";
                case decimal d:
                    return d.ToString("N2");
                default:
                    return valor.ToString().Trim();
            }
        }

        // ------------------------------------------------------------------ COMBOS

        public static void LlenarCombo(ComboBox cb, DataTable dt, string colId, string colTexto)
        {
            LlenarCombo(cb, dt.Rows.Cast<DataRow>(), colId, r => Texto(r[colTexto]));
        }

        public static void LlenarCombo(ComboBox cb, IEnumerable<DataRow> filas, string colId, Func<DataRow, string> texto)
        {
            cb.ItemsSource = filas
                .Select(r => new clsItem { Id = Convert.ToInt32(r[colId]), Texto = texto(r), Fila = r })
                .ToList();
            cb.SelectedItem = null;
        }

        public static int IdSeleccionado(ComboBox cb) => (cb.SelectedItem as clsItem)?.Id ?? 0;

        public static clsItem ItemSeleccionado(ComboBox cb) => cb.SelectedItem as clsItem;

        public static void SeleccionarId(ComboBox cb, object id)
        {
            int valor = id is null || id is DBNull ? 0 : Convert.ToInt32(id);
            cb.SelectedItem = (cb.ItemsSource as IEnumerable<clsItem>)?.FirstOrDefault(i => i.Id == valor);
        }

        // ------------------------------------------------------------------ CONVERSIONES

        public static string Texto(object v) => v is null || v is DBNull ? "" : v.ToString().Trim();

        /// <summary>"" o espacios -> null (se guarda NULL en la BD).</summary>
        public static string NullSiVacio(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        public static int Entero(string s) => int.TryParse(s, out int n) ? n : 0;

        public static DateTime? Fecha(object v) => v is DateTime f ? f : (DateTime?)null;

        // ------------------------------------------------------------------ MENSAJES
        // Avalonia no trae MessageBox, así que se arma una ventanita sencilla.

        public static Task Mostrar(Window owner, string mensaje, string titulo = "Licorería El Maguey")
            => CrearDialogo(owner, mensaje, titulo, false);

        public static Task<bool> Confirmar(Window owner, string mensaje, string titulo = "Confirmar")
            => CrearDialogo(owner, mensaje, titulo, true);

        public static Task MostrarError(Window owner, Exception ex)
        {
            string mensaje = ex is SqlException sql ? TraducirSql(sql) : ex.Message;
            return Mostrar(owner, mensaje, "Error");
        }

        private static string TraducirSql(SqlException ex)
        {
            switch (ex.Number)
            {
                case 547:
                    return "La operación viola una regla de la base de datos: el registro está relacionado con otros datos (FOREIGN KEY) o un valor no cumple un CHECK.\n\nDetalle: " + ex.Message;
                case 2627:
                case 2601:
                    return "Ya existe un registro con ese valor (UNIQUE).\n\nDetalle: " + ex.Message;
                case 3201:
                    return "SQL Server no pudo abrir o crear el archivo de respaldo. Revisa que la carpeta exista en el equipo del servidor y que la cuenta del servicio de SQL Server tenga permiso de escritura.\n\nDetalle: " + ex.Message;
                case 3101:
                    return "No se pudo obtener acceso exclusivo a la base de datos. Cierra otras conexiones (por ejemplo SSMS con la base seleccionada) e inténtalo de nuevo.\n\nDetalle: " + ex.Message;
                case 262:
                case 229:
                case 3110:
                case 5011:
                    return "El usuario de la conexión no tiene permisos suficientes (respaldar requiere db_backupoperator; restaurar requiere sysadmin o dbcreator).\n\nDetalle: " + ex.Message;
                case 515:
                    return "Falta un campo obligatorio (NOT NULL).\n\nDetalle: " + ex.Message;
                case -1:
                case 2:
                case 53:
                case 18456:
                    return "No se pudo conectar al servidor. Revisa la cadena de conexión en Clases/clsGlobal.cs.\n\nDetalle: " + ex.Message;
                default:
                    return ex.Message;
            }
        }

        private static async Task<bool> CrearDialogo(Window owner, string mensaje, string titulo, bool confirmar)
        {
            Window dlg = new Window
            {
                Title = titulo,
                Width = 440,
                SizeToContent = SizeToContent.Height,
                CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            Button btnSi = new Button { Content = confirmar ? "Sí" : "Aceptar", MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
            Button btnNo = new Button { Content = "No", MinWidth = 90, IsVisible = confirmar, HorizontalContentAlignment = HorizontalAlignment.Center };
            btnSi.Click += (_, _) => dlg.Close(true);
            btnNo.Click += (_, _) => dlg.Close(false);

            dlg.Content = new StackPanel
            {
                Margin = new Thickness(18),
                Spacing = 18,
                Children =
                {
                    new TextBlock { Text = mensaje, TextWrapping = TextWrapping.Wrap },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Spacing = 8,
                        Children = { btnSi, btnNo }
                    }
                }
            };

            return await dlg.ShowDialog<bool>(owner);
        }
    }
}
