using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmProductos : Window
    {
        private readonly clsProductos _producto = new clsProductos();

        public frmProductos()
        {
            InitializeComponent();
            Opened += (_, _) => { CargarCombos(); CargarLista(); };
        }

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbTipo, new clsTipos().Consultar(), "iID_TYPE", "vNAME_TYPE");
                clsUtilerias.LlenarCombo(cbMarca, new clsMarca().Consultar(), "iID_MARCA", "vNOMBRE_MARCA");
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
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _producto.Consultar(),
                    ("iID_PRODUCTO", "ID"),
                    ("vNAME_BOTELLA", "Botella"),
                    ("vNAME_TYPE", "Tipo"),
                    ("vNOMBRE_MARCA", "Marca"),
                    ("iPRESENTACION_ML", "ml"),
                    ("dGRADO_ALCOHOL", "Grado"),
                    ("iPRECIO_ACTUAL", "Precio"),
                    ("iSTOCK", "Stock"),
                    ("bESTADO", "Estado"));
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
            txtEstado.Text = "";
            txtNombre.Text = "";
            cbTipo.SelectedItem = null;
            cbMarca.SelectedItem = null;
            nudGrado.Value = 40;
            nudMl.Value = 750;
            nudPrecio.Value = 1;
            nudStock.Value = 5;
            txtAnio.Text = "";
            txtRegion.Text = "";
            txtPais.Text = "";
            txtNombre.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_PRODUCTO"]);
            txtEstado.Text = clsUtilerias.Formatear(fila["bESTADO"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNAME_BOTELLA"]);
            clsUtilerias.SeleccionarId(cbTipo, fila["iID_TYPE"]);
            clsUtilerias.SeleccionarId(cbMarca, fila["iID_MARCA"]);
            nudGrado.Value = Convert.ToDecimal(fila["dGRADO_ALCOHOL"]);
            nudMl.Value = Convert.ToDecimal(fila["iPRESENTACION_ML"]);
            nudPrecio.Value = Convert.ToDecimal(fila["iPRECIO_ACTUAL"]);
            nudStock.Value = Convert.ToDecimal(fila["iSTOCK"]);
            txtAnio.Text = clsUtilerias.Texto(fila["siANIO"]);
            txtRegion.Text = clsUtilerias.Texto(fila["vREGION"]);
            txtPais.Text = clsUtilerias.Texto(fila["vPAIS"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            short? anio = null;
            if (!string.IsNullOrWhiteSpace(txtAnio.Text))
            {
                if (!short.TryParse(txtAnio.Text.Trim(), out short a) || a < 1800 || a > DateTime.Today.Year)
                {
                    await clsUtilerias.Mostrar(this, "El año no es válido.");
                    return;
                }
                anio = a;
            }
            if (string.IsNullOrWhiteSpace(txtNombre.Text) ||
                clsUtilerias.IdSeleccionado(cbTipo) == 0 ||
                clsUtilerias.IdSeleccionado(cbMarca) == 0)
            {
                await clsUtilerias.Mostrar(this, "Escribe el nombre y selecciona tipo y marca.");
                return;
            }

            try
            {
                _producto.IdProducto = clsUtilerias.Entero(txtId.Text);
                _producto.NombreBotella = txtNombre.Text.Trim();
                _producto.IdTipo = clsUtilerias.IdSeleccionado(cbTipo);
                _producto.IdMarca = clsUtilerias.IdSeleccionado(cbMarca);
                _producto.GradoAlcohol = nudGrado.Value ?? 0;
                _producto.PresentacionMl = (int)(nudMl.Value ?? 0);
                _producto.PrecioActual = (int)(nudPrecio.Value ?? 0);
                _producto.Stock = (int)(nudStock.Value ?? 0);
                _producto.Anio = anio;
                _producto.Region = clsUtilerias.NullSiVacio(txtRegion.Text);
                _producto.Pais = clsUtilerias.NullSiVacio(txtPais.Text);
                await clsUtilerias.Mostrar(this, _producto.Guardar());
                Limpiar();
                CargarLista();
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }

        private async void btnBaja_Click(object sender, RoutedEventArgs e) => await CambiarEstado(false);

        private async void btnReactivar_Click(object sender, RoutedEventArgs e) => await CambiarEstado(true);

        private async Task CambiarEstado(bool activar)
        {
            int id = clsUtilerias.Entero(txtId.Text);
            if (id == 0)
            {
                await clsUtilerias.Mostrar(this, "Selecciona un producto de la lista.");
                return;
            }
            string accion = activar ? "reactivar" : "dar de baja";
            if (!await clsUtilerias.Confirmar(this, $"¿Deseas {accion} \"{txtNombre.Text}\"?"))
                return;
            try
            {
                _producto.IdProducto = id;
                await clsUtilerias.Mostrar(this, activar ? _producto.Reactivar() : _producto.DarDeBaja());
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
