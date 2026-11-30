using System.Data;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class frmEmpleado : Window
    {
        private readonly clsEmpleado _empleado = new clsEmpleado();
        private static readonly string[] DIAS = { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        public frmEmpleado()
        {
            InitializeComponent();
            // siDESCANSO_DAY: 1 = Lunes ... 7 = Domingo
            cbDescanso.ItemsSource = DIAS.Select((d, i) => new clsItem { Id = i + 1, Texto = d }).ToList();
            Opened += (_, _) => { CargarCombos(); CargarLista(); };
        }

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbPuesto, new clsPuestos().Consultar(), "iID_PUESTO", "vNOMBRE_PUESTO");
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
                clsUtilerias.LlenarGrid(dgDatos, lblVacio, _empleado.Consultar(),
                    ("iID_EMPLEADO", "ID"),
                    ("vNOMBRE", "Nombre"),
                    ("vAP_PAT", "Ap. paterno"),
                    ("vAP_MAT", "Ap. materno"),
                    ("cCURP", "CURP"),
                    ("cRFC", "RFC"),
                    ("cTELEFONO", "Teléfono"),
                    ("vNOMBRE_PUESTO", "Puesto"),
                    ("bESTADO", "Estado"),
                    ("daFECHA_BAJA", "Fecha baja"));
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
            txtApPat.Text = "";
            txtApMat.Text = "";
            txtCurp.Text = "";
            txtRfc.Text = "";
            txtTelefono.Text = "";
            cbDescanso.SelectedItem = null;
            cbPuesto.SelectedItem = null;
            txtNombre.Focus();
        }

        private void dgDatos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgDatos.SelectedItem is not DataRow fila) return;
            txtId.Text = clsUtilerias.Texto(fila["iID_EMPLEADO"]);
            txtEstado.Text = clsUtilerias.Formatear(fila["bESTADO"]);
            txtNombre.Text = clsUtilerias.Texto(fila["vNOMBRE"]);
            txtApPat.Text = clsUtilerias.Texto(fila["vAP_PAT"]);
            txtApMat.Text = clsUtilerias.Texto(fila["vAP_MAT"]);
            txtCurp.Text = clsUtilerias.Texto(fila["cCURP"]);
            txtRfc.Text = clsUtilerias.Texto(fila["cRFC"]);
            txtTelefono.Text = clsUtilerias.Texto(fila["cTELEFONO"]);
            clsUtilerias.SeleccionarId(cbDescanso, fila["siDESCANSO_DAY"]);
            clsUtilerias.SeleccionarId(cbPuesto, fila["iID_PUESTO"]);
        }

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Limpiar();

        private string Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text)) return "Escribe el nombre.";
            if (string.IsNullOrWhiteSpace(txtApPat.Text)) return "Escribe el apellido paterno.";
            if ((txtCurp.Text ?? "").Trim().Length != 18) return "La CURP debe tener 18 caracteres.";
            if ((txtRfc.Text ?? "").Trim().Length != 13) return "El RFC debe tener 13 caracteres.";
            string tel = txtTelefono.Text?.Trim() ?? "";
            if (tel != "" && !Regex.IsMatch(tel, @"^\d{10}$")) return "El teléfono debe tener 10 dígitos (o dejarse vacío).";
            if (clsUtilerias.IdSeleccionado(cbDescanso) == 0) return "Selecciona el día de descanso.";
            if (clsUtilerias.IdSeleccionado(cbPuesto) == 0) return "Selecciona el puesto.";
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
                _empleado.IdEmpleado = clsUtilerias.Entero(txtId.Text);
                _empleado.Nombre = txtNombre.Text.Trim();
                _empleado.ApPaterno = txtApPat.Text.Trim();
                _empleado.ApMaterno = clsUtilerias.NullSiVacio(txtApMat.Text);
                _empleado.Curp = txtCurp.Text.Trim().ToUpper();
                _empleado.Rfc = txtRfc.Text.Trim().ToUpper();
                _empleado.Telefono = clsUtilerias.NullSiVacio(txtTelefono.Text);
                _empleado.DiaDescanso = (short)clsUtilerias.IdSeleccionado(cbDescanso);
                _empleado.IdPuesto = clsUtilerias.IdSeleccionado(cbPuesto);
                await clsUtilerias.Mostrar(this, _empleado.Guardar());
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
                await clsUtilerias.Mostrar(this, "Selecciona un empleado de la lista.");
                return;
            }
            string accion = activar ? "reactivar" : "dar de baja";
            if (!await clsUtilerias.Confirmar(this, $"¿Deseas {accion} a {txtNombre.Text} {txtApPat.Text}?"))
                return;
            try
            {
                _empleado.IdEmpleado = id;
                await clsUtilerias.Mostrar(this, activar ? _empleado.Reactivar() : _empleado.DarDeBaja());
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
