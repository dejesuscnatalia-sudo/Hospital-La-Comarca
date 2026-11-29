using System.Data;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmCliente : Window
    {
        private readonly clsCliente _cliente = new clsCliente();

        public frmCliente()
        {
            InitializeComponent();
            Opened += (_, _) => CargarLista();
        }

        private void CargarLista()
        {
            try
            {
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _cliente.Consultar(),
                    ("iID_CLIENTE", "ID"),
                    ("vNOMBRE", "Nombre"),
                    ("vAPELLIDO_P", "Ap. paterno"),
                    ("vAPELLIDO_M", "Ap. materno"),
                    ("cRFC", "RFC"),
                    ("daFECHA_NAC", "Nacimiento"),
                    ("cTELEFONO", "Teléfono"),
                    ("vCORREO", "Correo"),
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
            txtApellidoP.Text = "";
            txtApellidoM.Text = "";
            txtRfc.Text = "";
            dtpFechaNac.SelectedDate = null;
            txtTelefono.Text = "";
            txtCorreo.Text = "";
            txtRazonSocial.Text = "";
            txtCodigoPostal.Text = "";
            txtNombre.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_CLIENTE"]);
            txtEstado.Text = clsUtilerias.Formatear(fila["bESTADO"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNOMBRE"]);
            txtApellidoP.Text = clsUtilerias.Texto(fila["vAPELLIDO_P"]);
            txtApellidoM.Text = clsUtilerias.Texto(fila["vAPELLIDO_M"]);
            txtRfc.Text = clsUtilerias.Texto(fila["cRFC"]);
            dtpFechaNac.SelectedDate = clsUtilerias.Fecha(fila["daFECHA_NAC"]);
            txtTelefono.Text = clsUtilerias.Texto(fila["cTELEFONO"]);
            txtCorreo.Text = clsUtilerias.Texto(fila["vCORREO"]);
            txtRazonSocial.Text = clsUtilerias.Texto(fila["vRAZON_SOCIAL"]);
            txtCodigoPostal.Text = clsUtilerias.Texto(fila["cCODIGO_POSTAL"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text)) return "Escribe el nombre.";
            if ((txtRfc.Text ?? "").Trim().Length != 13) return "El RFC debe tener 13 caracteres.";
            if (dtpFechaNac.SelectedDate == null) return "Selecciona la fecha de nacimiento.";
            // Misma regla que CK_CLIENTE_EDAD (DATEDIFF(YEAR, ...) >= 18)
            if (DateTime.Today.Year - dtpFechaNac.SelectedDate.Value.Year < 18) return "El cliente debe ser mayor de edad.";
            string tel = txtTelefono.Text?.Trim() ?? "";
            if (tel != "" && !Regex.IsMatch(tel, @"^\d{10}$")) return "El teléfono debe tener 10 dígitos (o dejarse vacío).";
            string cp = txtCodigoPostal.Text?.Trim() ?? "";
            if (cp != "" && !Regex.IsMatch(cp, @"^\d{5}$")) return "El código postal debe tener 5 dígitos.";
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
                _cliente.IdCliente = clsUtilerias.Entero(txtId.Text);
                _cliente.Nombre = txtNombre.Text.Trim();
                _cliente.ApellidoP = clsUtilerias.NullSiVacio(txtApellidoP.Text);
                _cliente.ApellidoM = clsUtilerias.NullSiVacio(txtApellidoM.Text);
                _cliente.Rfc = txtRfc.Text.Trim().ToUpper();
                _cliente.FechaNacimiento = dtpFechaNac.SelectedDate?.Date;
                _cliente.Telefono = clsUtilerias.NullSiVacio(txtTelefono.Text);
                _cliente.Correo = clsUtilerias.NullSiVacio(txtCorreo.Text);
                _cliente.RazonSocial = clsUtilerias.NullSiVacio(txtRazonSocial.Text);
                _cliente.CodigoPostal = clsUtilerias.NullSiVacio(txtCodigoPostal.Text);
                await clsUtilerias.Mostrar(this, _cliente.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona un cliente de la lista.");
                return;
            }
            string accion = activar ? "reactivar" : "dar de baja";
            if (!await clsUtilerias.Confirmar(this, $"¿Deseas {accion} a {txtNombre.Text}?"))
                return;
            try
            {
                _cliente.IdCliente = id;
                await clsUtilerias.Mostrar(this, activar ? _cliente.Reactivar() : _cliente.DarDeBaja());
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
