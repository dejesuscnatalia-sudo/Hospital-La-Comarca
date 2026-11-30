using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    /// <summary>Respaldo completo y restauración integrados en la aplicación (requisito 4.9).</summary>
    public partial class frmRespaldo : Window
    {
        private readonly clsRespaldo _respaldo = new clsRespaldo();

        public frmRespaldo()
        {
            InitializeComponent();
            
            Opened += (_, _) =>
            {
                try
                {
                    lblBaseDatos.Text = $"Base de datos: {_respaldo.BaseDatos}   ·   Servidor: {_respaldo.Servidor}";
                }
                catch (Exception ex)
                {
                    _ = clsUtilerias.MostrarError(this, ex);
                    return;
                }
                txtCarpeta.Text = _respaldo.CarpetaPredeterminada();
                CargarHistorial();
            };
        }

        private void CargarHistorial()
        {
            try
            {
                clsUtilerias.LlenarGrid(dgRespaldos, lblSinRespaldos, _respaldo.HistorialRespaldos(),
                    ("FECHA", "Fecha"),
                    ("TIPO", "Tipo"),
                    ("TAMANO_MB", "Tamaño (MB)"),
                    ("ARCHIVO", "Archivo"));
                clsUtilerias.LlenarGrid(dgRestauraciones, lblSinRestauraciones, _respaldo.HistorialRestauraciones(),
                    ("FECHA", "Restaurado el"),
                    ("FECHA_RESPALDO", "Respaldo del"),
                    ("USUARIO", "Usuario"),
                    ("ARCHIVO", "Archivo"));
            }
            catch (Exception ex)
            {
                // Sin permiso para leer msdb el resto del formulario sigue funcionando
                Bitacora("No se pudo leer el historial: " + ex.Message);
            }
        }

        private void Bitacora(string texto)
        {
            txtBitacora.Text += $"[{DateTime.Now:HH:mm:ss}] {texto}{Environment.NewLine}";
            txtBitacora.CaretIndex = txtBitacora.Text.Length;
        }

        private void BitacoraServidor()
        {
            foreach (string m in _respaldo.Mensajes)
                Bitacora("   " + m);
        }

        private void Ocupado(bool ocupado)
        {
            btnRespaldar.IsEnabled = !ocupado;
            btnVerificar.IsEnabled = !ocupado;
            btnRestaurar.IsEnabled = !ocupado;
            Cursor = ocupado ? new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Wait) : Avalonia.Input.Cursor.Default;
        }

        // ------------------------------------------------------------------ EXAMINAR
        // Solo sirve si SQL Server está en este mismo equipo; si es remoto, escribe la ruta del servidor.

        private async void btnExaminarCarpeta_Click(object sender, RoutedEventArgs e)
        {
            IReadOnlyList<IStorageFolder> carpetas = await StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions { Title = "Carpeta para el respaldo", AllowMultiple = false });
            string ruta = carpetas.FirstOrDefault()?.TryGetLocalPath();
            if (!string.IsNullOrEmpty(ruta)) txtCarpeta.Text = ruta;
        }

        private async void btnExaminarArchivo_Click(object sender, RoutedEventArgs e)
        {
            IReadOnlyList<IStorageFile> archivos = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Archivo de respaldo",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Respaldo de SQL Server") { Patterns = new[] { "*.bak" } },
                    FilePickerFileTypes.All
                }
            });
            string ruta = archivos.FirstOrDefault()?.TryGetLocalPath();
            if (!string.IsNullOrEmpty(ruta)) txtArchivo.Text = ruta;
        }

        private void dgRespaldos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgRespaldos.SelectedItem is DataRow fila)
                txtArchivo.Text = clsUtilerias.Texto(fila["ARCHIVO"]);
        }

        // ------------------------------------------------------------------ RESPALDO

        private async void btnRespaldar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCarpeta.Text))
            {
                await clsUtilerias.Mostrar(this, "Escribe o elige la carpeta donde se guardará el respaldo.");
                return;
            }
            string ruta = _respaldo.ArmarRutaArchivo(txtCarpeta.Text);
            Ocupado(true);
            Bitacora($"Iniciando respaldo completo de {_respaldo.BaseDatos} en {ruta}");
            try
            {
                // Task.Run: la ventana no se congela mientras el servidor trabaja
                string resultado = await Task.Run(() => _respaldo.RespaldoCompleto(ruta));
                BitacoraServidor();
                Bitacora("Respaldo terminado.");
                txtArchivo.Text = ruta;
                CargarHistorial();
                await clsUtilerias.Mostrar(this, resultado);
            }
            catch (Exception ex)
            {
                Bitacora("ERROR: " + ex.Message);
                await clsUtilerias.MostrarError(this, ex);
            }
            finally
            {
                Ocupado(false);
            }
        }

        // ------------------------------------------------------------------ VERIFICAR

        private async void btnVerificar_Click(object sender, RoutedEventArgs e)
        {
            string ruta = txtArchivo.Text?.Trim();
            if (string.IsNullOrEmpty(ruta))
            {
                await clsUtilerias.Mostrar(this, "Elige el archivo de respaldo.");
                return;
            }
            Ocupado(true);
            Bitacora("Verificando " + ruta);
            try
            {
                string resultado = await Task.Run(() => _respaldo.Verificar(ruta));
                BitacoraServidor();
                await clsUtilerias.Mostrar(this, resultado);
            }
            catch (Exception ex)
            {
                Bitacora("ERROR: " + ex.Message);
                await clsUtilerias.MostrarError(this, ex);
            }
            finally
            {
                Ocupado(false);
            }
        }

        // ------------------------------------------------------------------ RESTAURAR

        private async void btnRestaurar_Click(object sender, RoutedEventArgs e)
        {
            string ruta = txtArchivo.Text?.Trim();
            if (string.IsNullOrEmpty(ruta))
            {
                await clsUtilerias.Mostrar(this, "Elige el archivo de respaldo.");
                return;
            }

            Ocupado(true);
            try
            {
                // Antes de restaurar se muestra qué contiene el archivo
                DataRow encabezado = await Task.Run(() => _respaldo.LeerEncabezado(ruta));
                string bdArchivo = clsUtilerias.Texto(encabezado["DatabaseName"]);
                string fechaArchivo = clsUtilerias.Formatear(encabezado["BackupFinishDate"]);

                string aviso = $"El archivo contiene un respaldo de \"{bdArchivo}\" del {fechaArchivo}.\n\n" +
                               $"Se reemplazará TODA la información actual de \"{_respaldo.BaseDatos}\" " +
                               "y se cerrarán las conexiones abiertas. ¿Continuar?";
                if (!string.Equals(bdArchivo, _respaldo.BaseDatos, StringComparison.OrdinalIgnoreCase))
                    aviso = "ATENCIÓN: el respaldo es de otra base de datos.\n\n" + aviso;

                if (!await clsUtilerias.Confirmar(this, aviso, "Confirmar restauración"))
                    return;

                Bitacora($"Restaurando {_respaldo.BaseDatos} desde {ruta}");
                string resultado = await Task.Run(() => _respaldo.Restaurar(ruta));
                BitacoraServidor();
                Bitacora("Restauración terminada.");
                CargarHistorial();
                await clsUtilerias.Mostrar(this, resultado);
            }
            catch (Exception ex)
            {
                Bitacora("ERROR: " + ex.Message);
                await clsUtilerias.MostrarError(this, ex);
            }
            finally
            {
                Ocupado(false);
            }
        }
    }
}
