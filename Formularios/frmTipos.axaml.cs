using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmTipos : Window
    {
        private readonly clsTipos _tipo = new clsTipos();

        public frmTipos()
        {
            InitializeComponent();
            Opened += (_, _) => { CargarCombos(); CargarLista(); };
        }

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbClasificacion, new clsClasificacion().Consultar(),
                                         "iID_CLASIFICATION", "vNAME_CLASIFICATION");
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
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _tipo.Consultar(),
                    ("iID_TYPE", "ID"),
                    ("vNAME_TYPE", "Tipo"),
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
            cbClasificacion.SelectedItem = null;
            txtNombre.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_TYPE"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNAME_TYPE"]);
            clsUtilerias.SeleccionarId(cbClasificacion, fila["iID_CLASIFICATION"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || clsUtilerias.IdSeleccionado(cbClasificacion) == 0)
            {
                await clsUtilerias.Mostrar(this, "Escribe el nombre y selecciona la clasificación.");
                return;
            }
            try
            {
                _tipo.IdTipo = clsUtilerias.Entero(txtId.Text);
                _tipo.Nombre = txtNombre.Text.Trim();
                _tipo.IdClasificacion = clsUtilerias.IdSeleccionado(cbClasificacion);
                await clsUtilerias.Mostrar(this, _tipo.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona un tipo de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar el tipo \"{txtNombre.Text}\"?"))
                return;
            try
            {
                _tipo.IdTipo = id;
                await clsUtilerias.Mostrar(this, _tipo.Eliminar());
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
