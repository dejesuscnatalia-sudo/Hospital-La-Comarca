using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmFormaPago : Window
    {
        private readonly clsFormaPago _formaPago = new clsFormaPago();

        public frmFormaPago()
        {
            InitializeComponent();
            Opened += (_, _) => CargarLista();
        }

        private void CargarLista()
        {
            try
            {
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _formaPago.Consultar(),
                    ("iID_FORMATO_PAGO", "ID"),
                    ("vNOMBRE_FORMATO", "Formato"));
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
            txtId.Text = clsUtilerias.Texto(fila["iID_FORMATO_PAGO"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNOMBRE_FORMATO"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                await clsUtilerias.Mostrar(this, "Escribe el nombre del formato de pago.");
                return;
            }
            try
            {
                _formaPago.IdFormatoPago = clsUtilerias.Entero(txtId.Text);
                _formaPago.Nombre = txtNombre.Text.Trim();
                await clsUtilerias.Mostrar(this, _formaPago.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona un formato de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar el formato \"{txtNombre.Text}\"?"))
                return;
            try
            {
                _formaPago.IdFormatoPago = id;
                await clsUtilerias.Mostrar(this, _formaPago.Eliminar());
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
