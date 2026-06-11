using PulperiaPOS.ApiClients;
using PulperiaPOS;
using System.Globalization;
using System.Net.Http;
using System.Windows;
using System.Windows.Media;

namespace PulperiaPOS.Views
{
    public partial class DashboardAdministrativoWindow : Window
    {
        private static readonly CultureInfo CostaRica = CultureInfo.GetCultureInfo("es-CR");

        public DashboardAdministrativoWindow()
        {
            InitializeComponent();
            FechaFinPicker.SelectedDate = DateTime.Today;
            FechaInicioPicker.SelectedDate = DateTime.Today.AddDays(-29);
            Loaded += async (_, _) => await CargarDashboardAsync();
        }

        private async void ActualizarButton_Click(object sender, RoutedEventArgs e) => await CargarDashboardAsync();

        private async void AplicarFiltrosButton_Click(object sender, RoutedEventArgs e) => await CargarDashboardAsync();

        private async void LimpiarFiltrosButton_Click(object sender, RoutedEventArgs e)
        {
            FechaFinPicker.SelectedDate = DateTime.Today;
            FechaInicioPicker.SelectedDate = DateTime.Today.AddDays(-29);
            DepartamentoTextBox.Clear();
            await CargarDashboardAsync();
        }

        private void VolverButton_Click(object sender, RoutedEventArgs e) => Close();

        private async Task CargarDashboardAsync()
        {
            if (!string.Equals(UserSession.RolUsuario, "Administrador", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "No tiene permisos para ver reportes administrativos.",
                    "Permisos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                Close();
                return;
            }

            var inicio = FechaInicioPicker.SelectedDate?.Date;
            var fin = FechaFinPicker.SelectedDate?.Date;
            if (!inicio.HasValue || !fin.HasValue || inicio.Value > fin.Value)
            {
                MessageBox.Show(
                    "Seleccione un rango de fechas válido.",
                    "Filtros",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            ActualizarButton.IsEnabled = false;
            EstadoTextBlock.Text = "Cargando dashboard...";

            try
            {
                var api = new ReportesApiClient();
                var response = await api.GetDashboardAsync(inicio.Value, fin.Value, DepartamentoTextBox.Text);
                if (response?.Success != true || response.Data == null)
                {
                    EstadoTextBlock.Text = response?.Message ?? "No se pudo cargar el dashboard.";
                    MessageBox.Show(
                        response?.Message ?? "No se pudo cargar el dashboard.",
                        "Dashboard",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                PintarDashboard(response.Data);
                EstadoTextBlock.Text = "Dashboard actualizado.";
            }
            catch (ApiAuthenticationException ex)
            {
                EstadoTextBlock.Text = "Sin permisos o sesión vencida.";
                MessageBox.Show(ex.Message, "Sesión no válida", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (HttpRequestException)
            {
                EstadoTextBlock.Text = "API no disponible.";
                MessageBox.Show(
                    "No se pudo cargar el dashboard. Verifique la conexión con el servidor.",
                    "API no disponible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (TaskCanceledException)
            {
                EstadoTextBlock.Text = "La API tardó demasiado en responder.";
                MessageBox.Show(
                    "No se pudo cargar el dashboard porque el servidor tardó demasiado en responder.",
                    "API no disponible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                EstadoTextBlock.Text = "No se pudo cargar el dashboard.";
                MessageBox.Show(
                    "No se pudo cargar el dashboard. Verifique la conexión con el servidor.\n\nDetalle: " + ex.Message,
                    "Dashboard",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                ActualizarButton.IsEnabled = true;
            }
        }

        private void PintarDashboard(DashboardReporteApiDto data)
        {
            UltimaActualizacionTextBlock.Text = $"Última actualización: {data.FechaActualizacion:dd/MM/yyyy HH:mm}";

            ConsumoDiaTextBlock.Text = Money(data.ConsumoDia);
            TransaccionesDiaTextBlock.Text = $"{data.TransaccionesDia} transacciones hoy";

            ConsumoMesTextBlock.Text = Money(data.ConsumoMes);
            var diferenciaMes = data.ConsumoMes - data.ConsumoMesAnterior;
            ComparacionMesTextBlock.Text = $"Mes anterior: {Money(data.ConsumoMesAnterior)} | Dif.: {Money(diferenciaMes)}";

            ConsumoPeriodoTextBlock.Text = Money(data.ConsumoPeriodo);
            TransaccionesPeriodoTextBlock.Text = $"{data.TransaccionesPeriodo} transacciones | Promedio: {Money(data.PromedioTransaccion)}";

            UltimoCorteTextBlock.Text = Money(data.TotalUltimoCorte);
            PeriodoCorteTextBlock.Text = data.PeriodoUltimoCorte;
            EstadoCorteTextBlock.Text = data.EstadoUltimoCorte;

            PendientePlanillaTextBlock.Text = Money(data.TotalPendientePlanilla);
            EmpleadosPendientesTextBlock.Text = $"{data.EmpleadosPendientesPlanilla} empleados pendientes";

            StockBajoTextBlock.Text = data.ProductosStockBajo.ToString("N0", CostaRica);
            StockBajoCard.BorderBrush = data.ProductosStockBajo == 0
                ? (Brush)FindResource("MercoricaBorderBrush")
                : data.ProductosStockBajo >= 5
                    ? (Brush)FindResource("MercoricaDangerBrush")
                    : (Brush)FindResource("MercoricaWarningBrush");
            StockBajoCard.BorderThickness = new Thickness(data.ProductosStockBajo == 0 ? 1 : 2);

            ConsumoPorDiaItems.ItemsSource = BuildBars(
                data.ConsumoPorDia,
                x => x.Fecha.ToString("dd/MM"),
                x => x.Total,
                x => $"{Money(x.Total)} ({x.CantidadTransacciones})");
            SinConsumoDiaTextBlock.Visibility = data.ConsumoPorDia.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            TopProductosItems.ItemsSource = BuildBars(
                data.TopProductos,
                x => $"{x.CodigoProducto} - {x.NombreProducto}",
                x => x.CantidadVendida,
                x => $"{x.CantidadVendida:N0} uds.");

            TopEmpleadosItems.ItemsSource = BuildBars(
                data.TopEmpleados,
                x => string.IsNullOrWhiteSpace(x.CodigoEmpleado) ? x.NombreEmpleado : $"{x.CodigoEmpleado} - {x.NombreEmpleado}",
                x => x.TotalConsumido,
                x => Money(x.TotalConsumido));

            DepartamentosItems.ItemsSource = BuildBars(
                data.ConsumoPorDepartamento,
                x => x.Departamento,
                x => x.TotalConsumido,
                x => Money(x.TotalConsumido));
            SinDepartamentoTextBlock.Visibility = data.ConsumoPorDepartamento.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            CortesItems.ItemsSource = BuildBars(
                data.CortesRecientes,
                x => $"{x.FechaInicio:dd/MM} - {x.FechaFin:dd/MM}",
                x => x.TotalCorte,
                x => Money(x.TotalCorte));

            UltimosConsumosGrid.ItemsSource = data.UltimosConsumos.Select(x => new UltimoConsumoRow(
                x.Fecha.ToString("dd/MM/yyyy"),
                x.NumeroRecibo,
                x.CodigoEmpleado,
                x.NombreEmpleado,
                Money(x.Total),
                string.IsNullOrWhiteSpace(x.UsuarioRegistro) ? "Sin usuario" : x.UsuarioRegistro)).ToList();

            StockBajoGrid.ItemsSource = data.ProductosStockBajoDetalle;

            CortesGrid.ItemsSource = data.CortesRecientes.Select(x => new CorteRecienteRow(
                $"{x.FechaInicio:dd/MM/yyyy} - {x.FechaFin:dd/MM/yyyy}",
                x.FechaGeneracion.ToString("dd/MM/yyyy HH:mm"),
                Money(x.TotalCorte),
                x.EmpleadosIncluidos,
                x.Estado)).ToList();
        }

        private static List<ChartBarItem> BuildBars<T>(
            IReadOnlyList<T> source,
            Func<T, string> label,
            Func<T, decimal> value,
            Func<T, string> valueText)
        {
            var max = source.Select(value).DefaultIfEmpty(0).Max();
            return source.Select(item =>
            {
                var current = value(item);
                return new ChartBarItem(
                    label(item),
                    valueText(item),
                    max <= 0 ? 0 : Math.Round((double)(current / max) * 100, 2));
            }).ToList();
        }

        private static string Money(decimal value) => value.ToString("C0", CostaRica);

        private sealed record ChartBarItem(string Label, string ValueText, double Percent);
        private sealed record UltimoConsumoRow(string FechaTexto, string NumeroRecibo, string CodigoEmpleado, string NombreEmpleado, string TotalTexto, string UsuarioRegistro);
        private sealed record CorteRecienteRow(string PeriodoTexto, string FechaGeneracionTexto, string TotalTexto, int EmpleadosIncluidos, string Estado);
    }
}
