using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        // Cada formulario se abre como diálogo: al volver al menú y abrir otro,
        // sus combos se recargan con los datos más recientes.
        private async void Abrir(Window frm) => await frm.ShowDialog(this);

        private void btnVentas_Click(object sender, RoutedEventArgs e) => Abrir(new frmVentas());
        private void btnPedidos_Click(object sender, RoutedEventArgs e) => Abrir(new frmPedidos());
        private void btnProductos_Click(object sender, RoutedEventArgs e) => Abrir(new frmProductos());
        private void btnClientes_Click(object sender, RoutedEventArgs e) => Abrir(new frmCliente());
        private void btnEmpleados_Click(object sender, RoutedEventArgs e) => Abrir(new frmEmpleado());
        private void btnProveedores_Click(object sender, RoutedEventArgs e) => Abrir(new frmProveedor());
        private void btnMarcas_Click(object sender, RoutedEventArgs e) => Abrir(new frmMarca());
        private void btnTipos_Click(object sender, RoutedEventArgs e) => Abrir(new frmTipos());
        private void btnClasificaciones_Click(object sender, RoutedEventArgs e) => Abrir(new frmClasificacion());
        private void btnPuestos_Click(object sender, RoutedEventArgs e) => Abrir(new frmPuestos());
        private void btnFormasPago_Click(object sender, RoutedEventArgs e) => Abrir(new frmFormaPago());
        private void btnRespaldo_Click(object sender, RoutedEventArgs e) => Abrir(new frmRespaldo());
        private void btnReportes_Click(object sender, RoutedEventArgs e) => Abrir(new frmReportes());

        private async void btnProbar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                clsConexion.ProbarConexion();
                await clsUtilerias.Mostrar(this, "Conexión correcta a la base de datos.");
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }
    }
}
