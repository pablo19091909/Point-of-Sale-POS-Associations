using PulperiaPOS.Services;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace PulperiaPOS.Views
{
    public partial class CortesConsumoWindow : Window
    {
        private readonly CorteConsumoService corteService = new();
        private DataTable? consumosPendientes;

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
                "¿Desea cerrar este corte? Los consumos incluidos no podran modificarse ni eliminarse.",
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
                "¿Desea anular este corte? Los consumos volveran a quedar pendientes si el corte no esta cerrado.",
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
                ResumenCorteDataGrid.ItemsSource = corteService.ObtenerResumenCorte(idCorte).DefaultView;
                DetalleCorteDataGrid.ItemsSource = corteService.ObtenerDetalleCorte(idCorte).DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar detalle del corte: " + ex.Message);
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
    }
}
