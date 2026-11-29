using System.Data;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmProveedor : Window
    {
        private readonly clsProveedor _proveedor = new clsProveedor();

        public frmProveedor()
        {
            InitializeComponent();
            Opened += (_, _) => { CargarCombos(); CargarLista(); };
        }

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbFormatoPago, new clsFormaPago().Consultar(),
                                         "iID_FORMATO_PAGO", "vNOMBRE_FORMATO");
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
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _proveedor.Consultar(),
                    ("iID_PROVEEDOR", "ID"),
                    ("vNAME_EMPRESA", "Empresa"),
                    ("vNAME_AGENT_VENT", "Agente"),
                    ("cNUM_TELEFONO", "Teléfono"),
                    ("vCORREO_EMPRESA", "Correo"),
                    ("cCUENTA_CLABE", "CLABE"),
                    ("vNOMBRE_FORMATO", "Pago"));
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
            txtEmpresa.Text = "";
            txtAgente.Text = "";
            txtTelefono.Text = "";
            txtCorreo.Text = "";
            txtClabe.Text = "";
            cbFormatoPago.SelectedItem = null;
            txtEmpresa.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_PROVEEDOR"]);
            txtEmpresa.Text = clsUtilerias.Texto(fila["vNAME_EMPRESA"]);
            txtAgente.Text = clsUtilerias.Texto(fila["vNAME_AGENT_VENT"]);
            txtTelefono.Text = clsUtilerias.Texto(fila["cNUM_TELEFONO"]);
            txtCorreo.Text = clsUtilerias.Texto(fila["vCORREO_EMPRESA"]);
            txtClabe.Text = clsUtilerias.Texto(fila["cCUENTA_CLABE"]);
            clsUtilerias.SeleccionarId(cbFormatoPago, fila["iID_FORMATO_PAGO"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtEmpresa.Text)) return "Escribe el nombre de la empresa.";
            if (string.IsNullOrWhiteSpace(txtAgente.Text)) return "Escribe el nombre del agente de ventas.";
            if (!Regex.IsMatch(txtTelefono.Text ?? "", @"^\d{10}$")) return "El teléfono debe tener 10 dígitos.";
            string clabe = txtClabe.Text?.Trim() ?? "";
            if (clabe != "" && !Regex.IsMatch(clabe, @"^\d{18}$")) return "La CLABE debe tener 18 dígitos (o dejarse vacía).";
            if (clsUtilerias.IdSeleccionado(cbFormatoPago) == 0) return "Selecciona el formato de pago.";
            return null;
        }

        private async void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            string error = Validar();
            if (error != null)
            {
                await clsUtilerias.Mostrar(this, error);
                return;
            }
            try
            {
                _proveedor.IdProveedor = clsUtilerias.Entero(txtId.Text);
                _proveedor.NombreEmpresa = txtEmpresa.Text.Trim();
                _proveedor.NombreAgente = txtAgente.Text.Trim();
                _proveedor.Telefono = txtTelefono.Text.Trim();
                _proveedor.Correo = clsUtilerias.NullSiVacio(txtCorreo.Text);
                _proveedor.CuentaClabe = clsUtilerias.NullSiVacio(txtClabe.Text);
                _proveedor.IdFormatoPago = clsUtilerias.IdSeleccionado(cbFormatoPago);
                await clsUtilerias.Mostrar(this, _proveedor.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona un proveedor de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar al proveedor \"{txtEmpresa.Text}\"?"))
                return;
            try
            {
                _proveedor.IdProveedor = id;
                await clsUtilerias.Mostrar(this, _proveedor.Eliminar());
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
