using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmMarca : Window
    {
        private readonly clsMarca _marca = new clsMarca();

        public frmMarca()
        {
            InitializeComponent();
            Opened += (_, _) => { CargarCombos(); CargarLista(); };
        }

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbProveedor, new clsProveedor().Consultar(),
                                         "iID_PROVEEDOR", "vNAME_EMPRESA");
            }
            catch (Exception ex)
            {
                _ = clsUtilerias.MostrarError(this, ex);
            }
        }

        private void CargarLista()
        {
            try
            {
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _marca.Consultar(),
                    ("iID_MARCA", "ID"),
                    ("vNOMBRE_MARCA", "Marca"),
                    ("vNAME_EMPRESA", "Proveedor"));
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
            cbProveedor.SelectedItem = null;
            txtNombre.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_MARCA"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNOMBRE_MARCA"]);
            clsUtilerias.SeleccionarId(cbProveedor, fila["iID_PROVEEDOR"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || clsUtilerias.IdSeleccionado(cbProveedor) == 0)
            {
                await clsUtilerias.Mostrar(this, "Escribe el nombre y selecciona el proveedor.");
                return;
            }
            try
            {
                _marca.IdMarca = clsUtilerias.Entero(txtId.Text);
                _marca.Nombre = txtNombre.Text.Trim();
                _marca.IdProveedor = clsUtilerias.IdSeleccionado(cbProveedor);
                await clsUtilerias.Mostrar(this, _marca.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona una marca de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar la marca \"{txtNombre.Text}\"?"))
                return;
            try
            {
                _marca.IdMarca = id;
                await clsUtilerias.Mostrar(this, _marca.Eliminar());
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
