using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    /// <summary>
    /// Maestro-detalle: el encabezado y los productos se capturan aquí mismo.
    /// Los renglones se acumulan en clsVentas.Detalle (DataTable) y al guardar
    /// se manda todo junto a sp_crud_ventas como dbo.type_venta_detalle.
    /// </summary>
    public partial class frmVentas : Window
    {
        private readonly clsVentas _venta = new clsVentas();

        public frmVentas()
        {
            InitializeComponent();
            Opened += (_, _) =>
            {
                CargarCombos();
                Nueva();
                CargarLista();
            };
        }

        // ------------------------------------------------------------------ CARGA

        private static string MarcaBaja(DataRow r) => Convert.ToBoolean(r["bESTADO"]) ? "" : " (baja)";

        private void CargarCombos()
        {
            try
            {
                clsUtilerias.LlenarCombo(cbCliente, new clsCliente().Consultar().Rows.Cast<DataRow>(), "iID_CLIENTE",
                    r => $"{r["vNOMBRE"]} {r["vAPELLIDO_P"]} {r["vAPELLIDO_M"]}".Trim() + MarcaBaja(r));

                clsUtilerias.LlenarCombo(cbEmpleado, new clsEmpleado().Consultar().Rows.Cast<DataRow>(), "iID_EMPLEADO",
                    r => $"{r["vNOMBRE"]} {r["vAP_PAT"]}" + MarcaBaja(r));

                clsUtilerias.LlenarCombo(cbFormatoPago, new clsFormaPago().Consultar(), "iID_FORMATO_PAGO", "vNOMBRE_FORMATO");

                // Solo productos activos. clsItem.Fila guarda el renglón para leer precio y stock.
                DataTable productos = new clsProductos().Consultar();
                clsUtilerias.LlenarCombo(cbProducto,
                    productos.Rows.Cast<DataRow>().Where(r => Convert.ToBoolean(r["bESTADO"])),
                    "iID_PRODUCTO",
                    r => $"{r["vNAME_BOTELLA"]} {r["iPRESENTACION_ML"]} ml - ${r["iPRECIO_ACTUAL"]} (stock {r["iSTOCK"]})");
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
                clsUtilerias.LlenarGrid(dgVentas, lblVacio, _venta.Consultar(),
                    ("iID_VENTA", "No."),
                    ("dtFECHA_VENT", "Fecha"),
                    ("CLIENTE", "Cliente"),
                    ("EMPLEADO", "Empleado"),
                    ("vNOMBRE_FORMATO", "Pago"),
                    ("dTOTAL", "Total"));
            }
            catch (Exception ex)
            {
                _ = clsUtilerias.MostrarError(this, ex);
            }
        }

        private void MostrarDetalle()
        {
            clsUtilerias.LlenarGrid(dgDetalle, lblDetalleVacio, _venta.Detalle,
                ("PRODUCTO", "Producto"),
                ("CANT_VENTA", "Cantidad"),
                ("PRECIO", "Precio"),
                ("SUBTOTAL", "Subtotal"));
            lblTotal.Text = $"Total: ${_venta.Total:N2}";
        }

        private void Nueva()
        {
            _venta.Limpiar();
            dgVentas.SelectedItem = null;
            txtId.Text = "";
            cbCliente.SelectedItem = null;
            cbEmpleado.SelectedItem = null;
            cbFormatoPago.SelectedItem = null;
            dtpFecha.SelectedDate = DateTime.Today;
            LimpiarRenglon();
            MostrarDetalle();
        }

        private void LimpiarRenglon()
        {
            cbProducto.SelectedItem = null;
            nudCantidad.Value = 1;
        }

        // ------------------------------------------------------------------ LISTA

        private void dgVentas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgVentas.SelectedItem is not DataRow fila) return;
            try
            {
                _venta.Cargar(Convert.ToInt32(fila["iID_VENTA"]));
                txtId.Text = _venta.IdVenta.ToString();
                clsUtilerias.SeleccionarId(cbCliente, _venta.IdCliente);
                clsUtilerias.SeleccionarId(cbEmpleado, _venta.IdEmpleado);
                clsUtilerias.SeleccionarId(cbFormatoPago, _venta.IdFormatoPago);
                dtpFecha.SelectedDate = _venta.FechaVenta?.Date;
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

            if (producto == null) { await clsUtilerias.Mostrar(this, "Selecciona un producto."); return; }
            if (cantidad <= 0) { await clsUtilerias.Mostrar(this, "La cantidad debe ser mayor a 0."); return; }

            // En una venta nueva se valida contra el stock disponible
            int stock = Convert.ToInt32(producto.Fila["iSTOCK"]);
            int yaAgregado = _venta.CantidadEnDetalle(producto.Id);
            if (_venta.IdVenta == 0 && cantidad + yaAgregado > stock)
            {
                await clsUtilerias.Mostrar(this, $"Stock insuficiente. Disponible: {stock}, en la venta: {yaAgregado}.");
                return;
            }

            string nombre = Convert.ToString(producto.Fila["vNAME_BOTELLA"]) + " " + producto.Fila["iPRESENTACION_ML"] + " ml";
            decimal precio = Convert.ToDecimal(producto.Fila["iPRECIO_ACTUAL"]);
            _venta.AgregarProducto(producto.Id, nombre, (short)cantidad, precio);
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
            _venta.QuitarProducto(fila);
            MostrarDetalle();
        }

        // ------------------------------------------------------------------ ACCIONES

        private void btnNuevo_Click(object sender, RoutedEventArgs e) => Nueva();

        private string Validar()
        {
            if (clsUtilerias.IdSeleccionado(cbCliente) == 0) return "Selecciona el cliente.";
            if (clsUtilerias.IdSeleccionado(cbEmpleado) == 0) return "Selecciona el empleado.";
            if (clsUtilerias.IdSeleccionado(cbFormatoPago) == 0) return "Selecciona el formato de pago.";
            if (dtpFecha.SelectedDate == null) return "Selecciona la fecha.";
            if (_venta.Detalle.Rows.Count == 0) return "Agrega al menos un producto a la venta.";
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
                // Si se edita una venta y no se cambió el día, se conserva la hora original;
                // si es nueva (o cambió el día) se usa la hora actual.
                DateTime dia = dtpFecha.SelectedDate.Value.Date;
                DateTime? original = _venta.IdVenta != 0 ? _venta.FechaVenta : null;
                _venta.FechaVenta = original.HasValue && original.Value.Date == dia
                    ? original
                    : dia.Add(DateTime.Now.TimeOfDay);

                _venta.IdVenta = clsUtilerias.Entero(txtId.Text);
                _venta.IdCliente = clsUtilerias.IdSeleccionado(cbCliente);
                _venta.IdEmpleado = clsUtilerias.IdSeleccionado(cbEmpleado);
                _venta.IdFormatoPago = clsUtilerias.IdSeleccionado(cbFormatoPago);
                await clsUtilerias.Mostrar(this, _venta.Guardar());
                Nueva();
                CargarCombos();   // refresca el stock mostrado en el combo de productos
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
                await clsUtilerias.Mostrar(this, "Selecciona una venta de la lista.");
                return;
            }
            if (!await clsUtilerias.Confirmar(this, $"¿Eliminar la venta {id} y todo su detalle?"))
                return;
            try
            {
                _venta.IdVenta = id;
                await clsUtilerias.Mostrar(this, _venta.Eliminar());
                Nueva();
                CargarLista();
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }
    }
}
