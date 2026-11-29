using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmClasificacion : Window
    {
        private readonly clsClasificacion _clasificacion = new clsClasificacion();

        public frmClasificacion()
        {
            InitializeComponent();
            Opened += (_, _) => CargarLista(); // se carga ya que la ventana es visible (para poder mostrar errores)
        }

        private void CargarLista()
        {
            try
            {
                DataTable dt = _clasificacion.Consultar();
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, dt,
                    ("iID_CLASIFICATION", "ID"),
                    ("vNAME_CLASIFICATION", "Clasificación"));
            }
            catch (Exception ex)
            {
                _ = clsUtilerias.MostrarError(this, ex);
            }
        }

        private void Limpiar()
        {
            dgDatos.SelectedItem = null;
            txtId.Text = "";
            txtNombre.Text = "";
            txtNombre.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_CLASIFICATION"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNAME_CLASIFICATION"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                await clsUtilerias.Mostrar(this, "Escribe el nombre de la clasificación.");
                return;
            }
            try
            {
                _clasificacion.IdClasificacion = clsUtilerias.Entero(txtId.Text);
                _clasificacion.Nombre = txtNombre.Text.Trim();
                await clsUtilerias.Mostrar(this, _clasificacion.Guardar());
                Limpiar();
                CargarLista();
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }

        private async void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            int id = clsUtilerias.Entero(txtId.Text);
            if (id == 0)
            {
                await clsUtilerias.Mostrar(this, "Selecciona una clasificación de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar la clasificación \"{txtNombre.Text}\"?"))
                return;
            try
            {
                _clasificacion.IdClasificacion = id;
                await clsUtilerias.Mostrar(this, _clasificacion.Eliminar());
                Limpiar();
                CargarLista();
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }
    }
}
