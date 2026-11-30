using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmPuestos : Window
    {
        private readonly clsPuestos _puesto = new clsPuestos();

        public frmPuestos()
        {
            InitializeComponent();
            Opened += (_, _) => CargarLista();
        }

        private void CargarLista()
        {
            try
            {
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _puesto.Consultar(),
                    ("iID_PUESTO", "ID"),
                    ("vNOMBRE_PUESTO", "Puesto"));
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
            txtId.Text = clsUtilerias.Texto(fila["iID_PUESTO"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNOMBRE_PUESTO"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                await clsUtilerias.Mostrar(this, "Escribe el nombre del puesto.");
                return;
            }
            try
            {
                _puesto.IdPuesto = clsUtilerias.Entero(txtId.Text);
                _puesto.Nombre = txtNombre.Text.Trim();
                await clsUtilerias.Mostrar(this, _puesto.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona un puesto de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar el puesto \"{txtNombre.Text}\"?"))
                return;
            try
            {
                _puesto.IdPuesto = id;
                await clsUtilerias.Mostrar(this, _puesto.Eliminar());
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
