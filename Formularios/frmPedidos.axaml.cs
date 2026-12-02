using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    /// <summary>
    /// Maestro-detalle: el encabezado y los productos se capturan aquí mismo.
    /// Los renglones se acumulan en clsPedidos.Detalle (DataTable) y al guardar
    /// se manda todo junto a sp_crud_pedidos como dbo.type_pedidos_detalle.
    /// </summary>
    public partial class frmPedidos : Window
    {
        private readonly clsPedidos _pedido = new clsPedidos();

        public frmPedidos()
        {
            InitializeComponent();
            Opened += (_, _) =>
            {
                CargarCombos();
                Nuevo();
                CargarLista();
            };
        }

        // ------------------------------------------------------------------ CARGA

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbProveedor, new clsProveedor().Consultar(), "iID_PROVEEDOR", "vNAME_EMPRESA");

                // Solo productos activos
                DataTable productos = new clsProductos().Consultar();
                clsUtilerias.LlenarCombo(cbProducto,
                    productos.Rows.Cast<DataRow>().Where(r => Convert.ToBoolean(r["bESTADO"])),
                    "iID_PRODUCTO",
                    r => $"{r["vNAME_BOTELLA"]} {r["iPRESENTACION_ML"]} ml ({r["vNOMBRE_MARCA"]})");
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
                clsUtilerias.LlenarGrid(dgPedidos, lblVacio, _pedido.Consultar(),
                    ("iID_PEDIDO", "No."),
                    ("dtFECHA_PEDIDO", "Fecha"),
                    ("vNAME_EMPRESA", "Proveedor"),
                    ("iTOTAL_LIQUIDAR", "Total"),
                    ("dtFECHA_LLEGADAPED", "Llegada"),
                    ("dtFECHA_LIQUIDACION", "Liquidado"),
                    ("RECIBIDO", "En inventario"));
            }
            catch (Exception ex)
            {
                _ = clsUtilerias.MostrarError(this, ex);
            }
        }

        private void MostrarDetalle()
        {
            clsUtilerias.LlenarGrid(dgDetalle, lblDetalleVacio, _pedido.Detalle,
                ("PRODUCTO", "Producto"),
                ("CANT_PEDIDO", "Cantidad"),
                ("COSTO_COMPRA", "Costo"),
                ("SUBTOTAL", "Subtotal"));
            lblTotal.Text = $"Total: ${_pedido.Total:N2}";
        }

        private void Nuevo()
        {
            _pedido.Limpiar();
            dgPedidos.SelectedItem = null;
            txtId.Text = "";
            cbProveedor.SelectedItem = null;
            dtpFechaPedido.SelectedDate = DateTime.Today;
            dtpLlegada.SelectedDate = null;
            dtpLiquidacion.SelectedDate = null;
            LimpiarRenglon();
            MostrarDetalle();
        }

        private void LimpiarRenglon()
        {
            cbProducto.SelectedItem = null;
            nudCantidad.Value = 1;
            nudCosto.Value = null;
        }

        // ------------------------------------------------------------------ LISTA

        private void dgPedidos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgPedidos.SelectedItem is not DataRow fila) return;
            try
            {
                _pedido.Cargar(Convert.ToInt32(fila["iID_PEDIDO"]));
                txtId.Text = _pedido.IdPedido.ToString();
                clsUtilerias.SeleccionarId(cbProveedor, _pedido.IdProveedor);
                dtpFechaPedido.SelectedDate = _pedido.FechaPedido;
                dtpLlegada.SelectedDate = _pedido.FechaLlegada;
                dtpLiquidacion.SelectedDate = _pedido.FechaLiquidacion;
                LimpiarRenglon();
                MostrarDetalle();
            }
            catch (Exception ex)
            {
                _ = clsUtilerias.MostrarError(this, ex);
            }
        }

        // ------------------------------------------------------------------ DETALLE

        private async void btnAgregar_Click(object sender, RoutedEventArgs e)
        {
            clsItem producto = clsUtilerias.ItemSeleccionado(cbProducto);
            int cantidad = (int)(nudCantidad.Value ?? 0);
            decimal costo = nudCosto.Value ?? 0;

            if (producto == null) { await clsUtilerias.Mostrar(this, "Selecciona un producto."); return; }
            if (cantidad <= 0) { await clsUtilerias.Mostrar(this, "La cantidad debe ser mayor a 0."); return; }
            if (costo <= 0) { await clsUtilerias.Mostrar(this, "Escribe el costo unitario de compra."); return; }

            _pedido.AgregarProducto(producto.Id, producto.Texto, cantidad, costo);
            LimpiarRenglon();
            MostrarDetalle();
        }

        private async void btnQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (dgDetalle.SelectedItem is not DataRow fila)
            {
                await clsUtilerias.Mostrar(this, "Selecciona el renglón que quieres quitar.");
                return;
            }
            _pedido.QuitarProducto(fila);
            MostrarDetalle();
        }

        // ------------------------------------------------------------------ ACCIONES

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Nuevo();

        private string Validar()
        {
            if (clsUtilerias.IdSeleccionado(cbProveedor) == 0) return "Selecciona el proveedor.";
            if (dtpFechaPedido.SelectedDate == null) return "Selecciona la fecha del pedido.";
            DateTime fecha = dtpFechaPedido.SelectedDate.Value.Date;
            // Mismas reglas que CK_PEDIDOS_LLEGADA y CK_PEDIDOS_LIQ
            if (dtpLlegada.SelectedDate != null && dtpLlegada.SelectedDate.Value.Date < fecha)
                return "La fecha de llegada no puede ser anterior a la del pedido.";
            if (dtpLiquidacion.SelectedDate != null && dtpLiquidacion.SelectedDate.Value.Date < fecha)
                return "La fecha de liquidación no puede ser anterior a la del pedido.";
            if (_pedido.Detalle.Rows.Count == 0) return "Agrega al menos un producto al pedido.";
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
                _pedido.IdPedido = clsUtilerias.Entero(txtId.Text);
                _pedido.IdProveedor = clsUtilerias.IdSeleccionado(cbProveedor);
                _pedido.FechaPedido = dtpFechaPedido.SelectedDate?.Date;
                _pedido.FechaLlegada = dtpLlegada.SelectedDate?.Date;
                _pedido.FechaLiquidacion = dtpLiquidacion.SelectedDate?.Date;
                await clsUtilerias.Mostrar(this, _pedido.Guardar());
                Nuevo();
                CargarLista();
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }

        private async void btnRecibir_Click(object sender, RoutedEventArgs e)
        {
            int id = clsUtilerias.Entero(txtId.Text);
            if (id == 0)
            {
                await clsUtilerias.Mostrar(this, "Selecciona un pedido de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this,
                    $"¿Registrar la llegada del pedido {id}? Las cantidades se sumarán al inventario y el pedido ya no podrá modificarse."))
                return;
            try
            {
                _pedido.IdPedido = id;
                DateTime? llegada = dtpLlegada.SelectedDate?.Date ?? DateTime.Now;
                await clsUtilerias.Mostrar(this, _pedido.Recibir(llegada));
                Nuevo();
                CargarCombos();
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
                await clsUtilerias.Mostrar(this, "Selecciona un pedido de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar el pedido {id} y todo su detalle?"))
                return;
            try
            {
                _pedido.IdPedido = id;
                await clsUtilerias.Mostrar(this, _pedido.Eliminar());
                Nuevo();
                CargarLista();
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }
    }
}
