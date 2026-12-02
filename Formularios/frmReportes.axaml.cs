using System.Data;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LicoreriaElMaguey.Clases;

namespace LicoreriaElMaguey.Formularios
{
    /// <summary>
    /// Muestra las vistas (vw_*), la función fn_productos_mas_vendidos y las tablas de
    /// auditoría que llenan los triggers. No tiene SQL: todo está en clsReportes.
    /// </summary>
    public partial class frmReportes : Window
    {
        private readonly clsReportes _reportes = new clsReportes();

        public frmReportes()
        {
            InitializeComponent();
            Opened += (_, _) =>
            {
                cbReporte.ItemsSource = clsReportes.Disponibles;
                // Periodo predeterminado: mes en curso
                DateTime hoy = DateTime.Today;
                dtpInicio.SelectedDate = new DateTime(hoy.Year, hoy.Month, 1);
                dtpFin.SelectedDate = hoy;
                cbReporte.SelectedIndex = 0;
                Consultar();
            };
        }

        private void cbReporte_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool fechas = (cbReporte.SelectedItem as clsReportes.Reporte)?.UsaFechas ?? false;
            dtpInicio.IsEnabled = fechas;
            dtpFin.IsEnabled = fechas;
        }

        private void btnConsultar_Click(object sender, RoutedEventArgs e) => Consultar();

        private async void Consultar()
        {
            if (cbReporte.SelectedItem is not clsReportes.Reporte reporte) return;

            DateTime inicio = dtpInicio.SelectedDate?.Date ?? DateTime.Today;
            DateTime fin = dtpFin.SelectedDate?.Date ?? DateTime.Today;
            if (reporte.UsaFechas && fin < inicio)
            {
                await clsUtilerias.Mostrar(this, "La fecha final debe ser mayor o igual a la inicial.");
                return;
            }

            try
            {
                DataTable dt = _reportes.Consultar(reporte, inicio, fin);

                // Columnas tal como las define la vista: "TOTAL_VENDIDO" -> "TOTAL VENDIDO"
                var columnas = dt.Columns.Cast<DataColumn>()
                                 .Select(c => (c.ColumnName, c.ColumnName.Replace('_', ' ')))
                                 .ToArray();
                clsUtilerias.LlenarGrid(dgReporte, lblVacio, dt, columnas);

                string resumen = $"Registros: {dt.Rows.Count}";
                if (!string.IsNullOrEmpty(reporte.ColumnaTotal) && dt.Columns.Contains(reporte.ColumnaTotal))
                    resumen += $"     {reporte.ColumnaTotal.Replace('_', ' ')}: ${clsReportes.Total(dt, reporte.ColumnaTotal):N2}";
                lblResumen.Text = resumen;
            }
            catch (Exception ex)
            {
                await clsUtilerias.MostrarError(this, ex);
            }
        }
    }
}
