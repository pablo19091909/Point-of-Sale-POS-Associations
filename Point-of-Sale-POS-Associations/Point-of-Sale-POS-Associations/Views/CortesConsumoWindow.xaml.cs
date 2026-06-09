using PulperiaPOS.Services;
using Microsoft.Win32;
using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace PulperiaPOS.Views
{
    public partial class CortesConsumoWindow : Window
    {
        private readonly CorteConsumoService corteService = new();
        private DataTable? consumosPendientes;
        private DataTable? resumenDeduccionActual;
        private DataTable? detalleDeduccionActual;

        public CortesConsumoWindow()
        {
            InitializeComponent();
            FechaInicioPicker.SelectedDate = DateTime.Today;
            FechaFinPicker.SelectedDate = DateTime.Today;
            CargarCortes();
        }

        private void BuscarPendientes_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidarFechas(out DateTime fechaInicio, out DateTime fechaFin))
                return;

            try
            {
                consumosPendientes = corteService.ObtenerConsumosPendientes(fechaInicio, fechaFin);
                PendientesDataGrid.ItemsSource = consumosPendientes.DefaultView;
                TotalPrevioTextBlock.Text = $"Total previo: ₡{CalcularTotal(consumosPendientes):N2}";

                if (consumosPendientes.Rows.Count == 0)
                    MessageBox.Show("No hay consumos internos pendientes en el rango seleccionado.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al buscar consumos pendientes: " + ex.Message);
            }
        }

        private void CrearCorte_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidarFechas(out DateTime fechaInicio, out DateTime fechaFin))
                return;

            if (consumosPendientes == null || consumosPendientes.Rows.Count == 0)
            {
                MessageBox.Show("Busque consumos pendientes antes de crear el corte.");
                return;
            }

            try
            {
                int idCorte = corteService.CrearCorte(
                    fechaInicio,
                    fechaFin,
                    UserSession.IdUsuario,
                    ObservacionesTextBox.Text);

                MessageBox.Show($"Corte #{idCorte} creado correctamente.");
                consumosPendientes = null;
                PendientesDataGrid.ItemsSource = null;
                TotalPrevioTextBlock.Text = "Total previo: ₡0.00";
                ObservacionesTextBox.Clear();
                CargarCortes();
                CargarDetalleCorte(idCorte);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear corte: " + ex.Message);
            }
        }

        private void CargarCortes()
        {
            try
            {
                CortesDataGrid.ItemsSource = corteService.ObtenerCortes().DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar cortes: " + ex.Message);
            }
        }

        private void VerDetalleCorte_Click(object sender, RoutedEventArgs e)
        {
            int? idCorte = ObtenerIdCorteSeleccionado();
            if (idCorte == null)
            {
                MessageBox.Show("Seleccione un corte.");
                return;
            }

            CargarDetalleCorte(idCorte.Value);
        }

        private void CortesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int? idCorte = ObtenerIdCorteSeleccionado();
            if (idCorte != null)
                CargarDetalleCorte(idCorte.Value);
        }

        private void CerrarCorte_Click(object sender, RoutedEventArgs e)
        {
            int? idCorte = ObtenerIdCorteSeleccionado();
            if (idCorte == null)
            {
                MessageBox.Show("Seleccione un corte para cerrar.");
                return;
            }

            var confirmacion = MessageBox.Show(
                "¿Desea cerrar este corte? Los consumos incluidos no podrán modificarse ni eliminarse.",
                "Cerrar corte",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmacion != MessageBoxResult.Yes)
                return;

            try
            {
                corteService.CerrarCorte(idCorte.Value);
                MessageBox.Show("Corte cerrado correctamente.");
                CargarCortes();
                CargarDetalleCorte(idCorte.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cerrar corte: " + ex.Message);
            }
        }

        private void AnularCorte_Click(object sender, RoutedEventArgs e)
        {
            int? idCorte = ObtenerIdCorteSeleccionado();
            if (idCorte == null)
            {
                MessageBox.Show("Seleccione un corte para anular.");
                return;
            }

            var confirmacion = MessageBox.Show(
                "¿Desea anular este corte? Los consumos volverán a quedar pendientes si el corte no está cerrado.",
                "Anular corte",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmacion != MessageBoxResult.Yes)
                return;

            try
            {
                corteService.AnularCorte(idCorte.Value);
                MessageBox.Show("Corte anulado correctamente.");
                CargarCortes();
                CargarDetalleCorte(idCorte.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al anular corte: " + ex.Message);
            }
        }

        private void Refrescar_Click(object sender, RoutedEventArgs e)
        {
            CargarCortes();
        }

        private void Volver_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void CargarDetalleCorte(int idCorte)
        {
            try
            {
                resumenDeduccionActual = corteService.ObtenerResumenDeduccionPorCorte(idCorte);
                detalleDeduccionActual = corteService.ObtenerDetalleDeduccionPorCorte(idCorte);

                ResumenCorteDataGrid.ItemsSource = resumenDeduccionActual.DefaultView;
                DetalleCorteDataGrid.ItemsSource = corteService.ObtenerDetalleCorte(idCorte).DefaultView;
                ActualizarEncabezadoReporte(resumenDeduccionActual);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar detalle del corte: " + ex.Message);
            }
        }

        private void ExportarReporte_Click(object sender, RoutedEventArgs e)
        {
            int? idCorte = ObtenerIdCorteSeleccionado();
            if (idCorte == null)
            {
                MessageBox.Show("Seleccione un corte para exportar.");
                return;
            }

            try
            {
                resumenDeduccionActual = corteService.ObtenerResumenDeduccionPorCorte(idCorte.Value);
                if (resumenDeduccionActual.Rows.Count == 0)
                {
                    MessageBox.Show("El corte seleccionado no tiene consumos para exportar.");
                    return;
                }

                AdvertirSiCorteAbierto();
                AdvertirSiTotalNoCoincide(resumenDeduccionActual);

                string nombreArchivo = $"Deduccion_Corte_{idCorte.Value}_{DateTime.Today:yyyyMMdd}.csv";
                string? ruta = SolicitarRutaCsv(nombreArchivo);
                if (string.IsNullOrWhiteSpace(ruta))
                    return;

                ExportarCsv(
                    resumenDeduccionActual,
                    ruta,
                    new[]
                    {
                        ("idCorte", "ID Corte"),
                        ("fechaInicio", "Fecha Inicio"),
                        ("fechaFin", "Fecha Fin"),
                        ("estadoCorte", "Estado Corte"),
                        ("codigoEmpleado", "Codigo Empleado"),
                        ("nombreEmpleado", "Nombre Empleado"),
                        ("departamento", "Departamento"),
                        ("puesto", "Puesto"),
                        ("cantidadConsumos", "Cantidad Consumos"),
                        ("totalConsumido", "Total a Deducir")
                    });

                MessageBox.Show("Reporte exportado correctamente:\n" + ruta);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al exportar reporte: " + ex.Message);
            }
        }

        private void ExportarDetalle_Click(object sender, RoutedEventArgs e)
        {
            int? idCorte = ObtenerIdCorteSeleccionado();
            if (idCorte == null)
            {
                MessageBox.Show("Seleccione un corte para exportar el detalle.");
                return;
            }

            try
            {
                detalleDeduccionActual = corteService.ObtenerDetalleDeduccionPorCorte(idCorte.Value);
                if (detalleDeduccionActual.Rows.Count == 0)
                {
                    MessageBox.Show("El corte seleccionado no tiene detalle para exportar.");
                    return;
                }

                AdvertirSiCorteAbierto();

                string nombreArchivo = $"Detalle_Corte_{idCorte.Value}_{DateTime.Today:yyyyMMdd}.csv";
                string? ruta = SolicitarRutaCsv(nombreArchivo);
                if (string.IsNullOrWhiteSpace(ruta))
                    return;

                ExportarCsv(
                    detalleDeduccionActual,
                    ruta,
                    new[]
                    {
                        ("idCorte", "ID Corte"),
                        ("factura", "Factura"),
                        ("fecha", "Fecha"),
                        ("codigoEmpleado", "Codigo Empleado"),
                        ("empleado", "Empleado"),
                        ("departamento", "Departamento"),
                        ("puesto", "Puesto"),
                        ("idProducto", "ID Producto"),
                        ("producto", "Producto"),
                        ("cantidad", "Cantidad"),
                        ("precio_unitario", "Precio Unitario"),
                        ("subtotal", "Subtotal")
                    });

                MessageBox.Show("Detalle exportado correctamente:\n" + ruta);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al exportar detalle: " + ex.Message);
            }
        }

        private bool ValidarFechas(out DateTime fechaInicio, out DateTime fechaFin)
        {
            fechaInicio = DateTime.MinValue;
            fechaFin = DateTime.MinValue;

            if (FechaInicioPicker.SelectedDate == null)
            {
                MessageBox.Show("Seleccione la fecha de inicio.");
                return false;
            }

            if (FechaFinPicker.SelectedDate == null)
            {
                MessageBox.Show("Seleccione la fecha de fin.");
                return false;
            }

            fechaInicio = FechaInicioPicker.SelectedDate.Value.Date;
            fechaFin = FechaFinPicker.SelectedDate.Value.Date;

            if (fechaInicio > fechaFin)
            {
                MessageBox.Show("La fecha de inicio no puede ser mayor que la fecha de fin.");
                return false;
            }

            return true;
        }

        private int? ObtenerIdCorteSeleccionado()
        {
            if (CortesDataGrid.SelectedItem is not DataRowView row)
                return null;

            if (row["idCorte"] == DBNull.Value)
                return null;

            return Convert.ToInt32(row["idCorte"]);
        }

        private void ActualizarEncabezadoReporte(DataTable resumen)
        {
            if (resumen.Rows.Count == 0)
            {
                ReporteInfoTextBlock.Text = "El corte seleccionado no tiene consumos.";
                return;
            }

            DataRow primeraFila = resumen.Rows[0];
            int idCorte = Convert.ToInt32(primeraFila["idCorte"]);
            string fechaInicio = FormatearValorCsv(primeraFila["fechaInicio"]);
            string fechaFin = FormatearValorCsv(primeraFila["fechaFin"]);
            string estado = primeraFila["estadoCorte"].ToString() ?? string.Empty;
            decimal total = CalcularTotalPorColumna(resumen, "totalConsumido");

            ReporteInfoTextBlock.Text = $"Corte: #{idCorte} | Rango: {fechaInicio} - {fechaFin} | Estado: {estado} | Total general: ₡{total:N2}";
        }

        private void AdvertirSiCorteAbierto()
        {
            if (CortesDataGrid.SelectedItem is not DataRowView row)
                return;

            string estado = row["estado"]?.ToString() ?? string.Empty;
            if (estado.Equals("Abierto", StringComparison.OrdinalIgnoreCase))
                MessageBox.Show("Este corte aún está abierto. Se recomienda cerrarlo antes de usarlo para deducción de planilla.");
        }

        private void AdvertirSiTotalNoCoincide(DataTable resumen)
        {
            if (CortesDataGrid.SelectedItem is not DataRowView row || row["totalCorte"] == DBNull.Value)
                return;

            decimal totalCorte = Convert.ToDecimal(row["totalCorte"]);
            decimal totalResumen = CalcularTotalPorColumna(resumen, "totalConsumido");

            if (Math.Abs(totalCorte - totalResumen) > 0.01m)
                MessageBox.Show($"Advertencia: el total del corte (₡{totalCorte:N2}) no coincide con el total del reporte (₡{totalResumen:N2}).");
        }

        private static string? SolicitarRutaCsv(string nombreArchivo)
        {
            var dialog = new SaveFileDialog
            {
                FileName = nombreArchivo,
                Filter = "Archivo CSV (*.csv)|*.csv",
                DefaultExt = ".csv",
                AddExtension = true
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        private static void ExportarCsv(DataTable table, string ruta, (string columna, string titulo)[] columnas)
        {
            var builder = new StringBuilder();
            builder.AppendLine(string.Join(";", columnas.Select(c => EscaparCsv(c.titulo))));

            foreach (DataRow row in table.Rows)
            {
                var valores = columnas.Select(c => EscaparCsv(FormatearValorCsv(row[c.columna])));
                builder.AppendLine(string.Join(";", valores));
            }

            File.WriteAllText(ruta, builder.ToString(), Encoding.UTF8);
        }

        private static string FormatearValorCsv(object? valor)
        {
            if (valor == null || valor == DBNull.Value)
                return string.Empty;

            if (valor is DateTime fecha)
                return fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (valor is decimal decimalValor)
                return decimalValor.ToString("0.##", CultureInfo.InvariantCulture);

            if (valor is double doubleValor)
                return doubleValor.ToString("0.##", CultureInfo.InvariantCulture);

            if (valor is float floatValor)
                return floatValor.ToString("0.##", CultureInfo.InvariantCulture);

            return valor.ToString() ?? string.Empty;
        }

        private static string EscaparCsv(string valor)
        {
            if (valor.Contains(';') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r'))
                return "\"" + valor.Replace("\"", "\"\"") + "\"";

            return valor;
        }

        private static decimal CalcularTotal(DataTable table)
        {
            decimal total = 0;
            foreach (DataRow row in table.Rows)
            {
                if (row["totalEmpleado"] != DBNull.Value)
                    total += Convert.ToDecimal(row["totalEmpleado"]);
            }

            return total;
        }

        private static decimal CalcularTotalPorColumna(DataTable table, string columna)
        {
            decimal total = 0;
            foreach (DataRow row in table.Rows)
            {
                if (row[columna] != DBNull.Value)
                    total += Convert.ToDecimal(row[columna]);
            }

            return total;
        }
    }
}
