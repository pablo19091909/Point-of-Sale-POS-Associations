using PulperiaPOS.DataAccess;
using PulperiaPOS.ApiClients;
using PulperiaPOS.Views;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

using System.Drawing.Printing;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;




namespace PulperiaPOS
{
    public partial class VentasPage : Window
    {
        private List<ProductoVenta> productosEnVenta = new();
        private readonly List<ComboBoxItem> clientesComboItems = new();
        private bool filtrandoClientes;
        private static bool PermitirSqlFallback =>
            string.Equals(
                Environment.GetEnvironmentVariable("POS_WPF_ALLOW_SQL_FALLBACK"),
                "true",
                StringComparison.OrdinalIgnoreCase);

        public VentasPage()
        {
            InitializeComponent();
            CargarMetodoPago();
            CargarClientes();
            ActualizarTotal();
            this.Loaded += VentasPage_Loaded;


        }
        private async void CargarClientes()
        {
            clientesComboItems.Clear();
            ClienteComboBox.ItemsSource = null;

            try
            {
                var api = new ClientesApiClient();
                var result = await api.GetActivosAsync();

                if (result?.Success != true || result.Data == null)
                {
                MessageBox.Show(
                    result?.Message ?? "No se pudieron cargar los empleados/asociados desde la API.",
                    "Empleados/asociados",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                    IntentarCargarClientesDesdeSql("La API respondió sin datos válidos.");
                    return;
                }

                foreach (var cliente in result.Data)
                    AgregarClienteComboBox(cliente.IdCliente, cliente.Nombre, cliente.CodigoEmpleado, cliente.Departamento);

                AplicarFiltroClientes(string.Empty);
                ClienteComboBox.SelectedIndex = -1;
            }
            catch (HttpRequestException ex)
            {
                IntentarCargarClientesDesdeSql("No se pudo conectar con POS.Api para cargar empleados/asociados.\n\nDetalle: " + ex.Message);
            }
            catch (TaskCanceledException ex)
            {
                IntentarCargarClientesDesdeSql("La API tardó demasiado en responder al cargar empleados/asociados.\n\nDetalle: " + ex.Message);
            }
            catch (ApiAuthenticationException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Sesión no válida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar los empleados/asociados: " + ex.Message);
            }
        }

        private void IntentarCargarClientesDesdeSql(string mensaje)
        {
            if (!PermitirSqlFallback)
            {
                MessageBox.Show(
                    mensaje + "\n\nEl respaldo SQL directo está deshabilitado. Inicie POS.Api y vuelva a intentarlo.",
                    "API requerida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(
                mensaje + "\n\nSe usará respaldo SQL temporal porque POS_WPF_ALLOW_SQL_FALLBACK=true.",
                "Fallback SQL de desarrollo",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            CargarClientesDesdeSql();
        }

        // LEGACY/FALLBACK: solo desarrollo con POS_WPF_ALLOW_SQL_FALLBACK=true.
        private void CargarClientesDesdeSql()
        {
            ValidarSqlFallbackPermitido();
            clientesComboItems.Clear();
            ClienteComboBox.ItemsSource = null;

            using var connection = DBConnection.GetConnection();
            string query = @"
                SELECT
                    idCliente,
                    nombre,
                    codigo_empleado,
                    departamento
                FROM cliente
                WHERE estado_empleado = N'Activo'
                ORDER BY nombre";
            using var command = new SqlCommand(query, connection);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                string nombre = reader["nombre"].ToString() ?? "";
                string codigo = reader["codigo_empleado"]?.ToString() ?? "";
                string departamento = reader["departamento"]?.ToString() ?? "";
                int id = Convert.ToInt32(reader["idCliente"]);
                AgregarClienteComboBox(id, nombre, codigo, departamento);
            }

            AplicarFiltroClientes(string.Empty);
            ClienteComboBox.SelectedIndex = -1;
        }

        private void AgregarClienteComboBox(int id, string nombre, string? codigo, string? departamento)
        {
            string etiqueta = string.IsNullOrWhiteSpace(codigo) ? nombre : $"{codigo} - {nombre}";
            if (!string.IsNullOrWhiteSpace(departamento))
                etiqueta += $" ({departamento})";

            clientesComboItems.Add(new ComboBoxItem
            {
                Content = etiqueta,
                Tag = id
            });
        }

        private void AplicarFiltroClientes(string filtro)
        {
            filtrandoClientes = true;

            try
            {
                var texto = (filtro ?? string.Empty).Trim();
                var resultados = string.IsNullOrWhiteSpace(texto)
                    ? clientesComboItems
                    : clientesComboItems
                        .Where(item => (item.Content?.ToString() ?? string.Empty)
                            .IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToList();

                ClienteComboBox.ItemsSource = resultados;
            }
            finally
            {
                filtrandoClientes = false;
            }
        }

        private void CargarMetodoPago()
        {
            MetodoPagoComboBox.Items.Clear();
            MetodoPagoComboBox.Items.Add(new ComboBoxItem { Content = "Consumo Interno" });
            MetodoPagoComboBox.Items.Add(new ComboBoxItem { Content = "SINPE Móvil" });
            MetodoPagoComboBox.SelectedIndex = 0;
        }

        private void BuscarProductoTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AgregarProductoPorCodigo();
                e.Handled = true; // para evitar sonidos del sistema
            }
        }

        private void VentasPage_Loaded(object sender, RoutedEventArgs e)
        {
            ClienteComboBox.Focus();
        }

        private async void AgregarProductoPorCodigo()
        {
            await BuscarYAgregarProductoAsync(combinarProductoExistente: true);
        }



        private async void AgregarProducto_Click(object sender, RoutedEventArgs e)
        {
            await BuscarYAgregarProductoAsync(combinarProductoExistente: false);
        }

        private async Task BuscarYAgregarProductoAsync(bool combinarProductoExistente)
        {
            string textoBusqueda = BuscarProductoTextBox.Text.Trim();

            if (string.IsNullOrEmpty(textoBusqueda))
            {
                MessageBox.Show("Ingrese un código o nombre de producto para agregarlo al consumo.");
                return;
            }

            try
            {
                var api = new InventarioApiClient();
                var result = await api.BuscarAsync(textoBusqueda);

                if (result?.Success != true || result.Data == null)
                {
                    MessageBox.Show(
                        result?.Message ?? "No se pudo buscar el producto desde la API.",
                        "Productos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                    IntentarBuscarProductoDesdeSql(textoBusqueda, combinarProductoExistente, "La API respondió sin datos válidos para la búsqueda.");
                    return;
                }

                var producto = result.Data
                    .FirstOrDefault(p => string.Equals(p.IdProducto, textoBusqueda, StringComparison.OrdinalIgnoreCase))
                    ?? result.Data.FirstOrDefault();

                if (producto == null)
                {
                    MessageBox.Show("No se encontró un producto con ese código o nombre.");
                    return;
                }

                AgregarProductoAlCarrito(producto.IdProducto, producto.Nombre, Convert.ToDouble(producto.Precio), producto.Stock, combinarProductoExistente);
            }
            catch (HttpRequestException ex)
            {
                IntentarBuscarProductoDesdeSql(textoBusqueda, combinarProductoExistente, "No se pudo conectar con POS.Api para buscar productos.\n\nDetalle: " + ex.Message);
            }
            catch (TaskCanceledException ex)
            {
                IntentarBuscarProductoDesdeSql(textoBusqueda, combinarProductoExistente, "La API tardó demasiado en responder al buscar productos.\n\nDetalle: " + ex.Message);
            }
            catch (ApiAuthenticationException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Sesión no válida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo buscar el producto. Verifique los datos e intente nuevamente.\n\nDetalle: " + ex.Message);
            }
        }

        private void IntentarBuscarProductoDesdeSql(string textoBusqueda, bool combinarProductoExistente, string mensaje)
        {
            if (!PermitirSqlFallback)
            {
                MessageBox.Show(
                    mensaje + "\n\nEl respaldo SQL directo está deshabilitado. Inicie POS.Api y vuelva a intentarlo.",
                    "API requerida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(
                mensaje + "\n\nSe usará respaldo SQL temporal porque POS_WPF_ALLOW_SQL_FALLBACK=true.",
                "Fallback SQL de desarrollo",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            BuscarProductoDesdeSql(textoBusqueda, combinarProductoExistente);
        }

        // LEGACY/FALLBACK: solo desarrollo con POS_WPF_ALLOW_SQL_FALLBACK=true.
        private void BuscarProductoDesdeSql(string textoBusqueda, bool combinarProductoExistente)
        {
            ValidarSqlFallbackPermitido();
            using var connection = DBConnection.GetConnection();
            string query = "SELECT idProducto, nombre, precio, stock FROM inventario WHERE idProducto = @busqueda OR nombre LIKE @busquedaNombre";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@busqueda", textoBusqueda);
            command.Parameters.AddWithValue("@busquedaNombre", $"%{textoBusqueda}%");

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                string idProducto = reader["idProducto"].ToString() ?? "";
                string nombre = reader["nombre"].ToString() ?? "";
                double precio = reader["precio"] is decimal dec ? Convert.ToDouble(dec) : Convert.ToDouble(reader["precio"]);
                int stock = Convert.ToInt32(reader["stock"]);
                AgregarProductoAlCarrito(idProducto, nombre, precio, stock, combinarProductoExistente);
            }
            else
            {
                MessageBox.Show("No se encontró un producto con ese código o nombre.");
            }
        }

        private void AgregarProductoAlCarrito(string idProducto, string nombre, double precio, int stock, bool combinarProductoExistente)
        {
            if (stock <= 0)
            {
                MessageBox.Show("No hay stock suficiente para este producto.");
                return;
            }

            var productoExistente = productosEnVenta.FirstOrDefault(p => p.IdProducto == idProducto);
            if (combinarProductoExistente && productoExistente != null)
            {
                if (productoExistente.Cantidad + 1 > stock)
                {
                    MessageBox.Show("No hay stock suficiente para agregar otra unidad de este producto.");
                    return;
                }

                productoExistente.Cantidad += 1;
            }
            else
            {
                productosEnVenta.Add(new ProductoVenta
                {
                    IdProducto = idProducto,
                    Nombre = nombre,
                    PrecioUnitario = precio,
                    Cantidad = 1,
                    StockDisponible = stock
                });
            }

            ActualizarDataGrid();
            ActualizarTotal();
            BuscarProductoTextBox.Clear();
            BuscarProductoTextBox.Focus();
        }



        private void ActualizarDataGrid()
        {
            ProductosDataGrid.ItemsSource = null;
            ProductosDataGrid.ItemsSource = productosEnVenta;
        }

        private void EliminarProducto_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button boton && boton.DataContext is ProductoVenta producto)
            {
                productosEnVenta.Remove(producto);
                ActualizarDataGrid();
                ActualizarTotal();
            }
        }

        private void LimpiarTodo_Click(object sender, RoutedEventArgs e)
        {
            productosEnVenta.Clear();
            ActualizarDataGrid();
            ActualizarTotal();
            BuscarProductoTextBox.Focus();
        }

        private void ActualizarTotal()
        {
            double total = productosEnVenta.Sum(p => p.Subtotal);
            TotalVentaTextBlock.Text = $"₡{total:N2}";
        }

        private async void Pagar_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidarVenta()) return;

            if (string.IsNullOrWhiteSpace(ApiTokenStore.AccessToken))
            {
                MessageBox.Show(
                    "No hay una sesión API activa. Inicie sesión nuevamente antes de registrar consumos.",
                    "Sesión no válida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            string empleadoSeleccionado = (ClienteComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            string metodoPagoSeleccionado = ObtenerMetodoPagoSeleccionado();
            string numeroComprobante = metodoPagoSeleccionado.Contains("SINPE", StringComparison.OrdinalIgnoreCase)
                ? ComprobanteTextBox.Text.Trim()
                : string.Empty;
            double totalVenta = productosEnVenta.Sum(p => p.Subtotal);

            if (MessageBox.Show($"¿Desea registrar este consumo interno por ₡{totalVenta:N2}?", "Confirmar consumo", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            if (sender is Button boton)
                boton.IsEnabled = false;

            try
            {
                int idCliente = ObtenerIdClienteSeleccionado();
                var solicitud = new VentaApiRequest(
                    ClienteId: idCliente,
                    MetodoPago: metodoPagoSeleccionado,
                    NumeroVoucher: string.Empty,
                    NumeroComprobante: numeroComprobante,
                    MontoPagado: 0,
                    Items: productosEnVenta
                        .Select(p => new VentaItemApiRequest(p.IdProducto, p.Cantidad))
                        .ToList());

                var api = new VentasApiClient();
                var resultado = await api.CrearAsync(solicitud);

                if (resultado?.Success != true || resultado.Data == null)
                {
                    MessageBox.Show(
                        resultado?.Message ?? "La API no pudo registrar el consumo interno.",
                        "Registro de consumo",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                if (ImprimirReciboCheckBox != null && ImprimirReciboCheckBox.IsChecked == true)
                {
                    var lineas = productosEnVenta
                        .Select(p => $"{p.Nombre} x{p.Cantidad} @ ₡{p.PrecioUnitario:N2} = ₡{p.Subtotal:N2}")
                        .ToList();
                    string totalTexto = $"₡{resultado.Data.Total:N2}";
                    string fechaHora = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                    string printerName = new PrinterSettings().PrinterName;
                    string numeroFacturaTexto = resultado.Data.Factura.ToString();
                    string nombreCajero = UserSession.NombreUsuario ?? "Desconocido";

                    RawPrinterHelper.ImprimirComprobanteConsumoInterno(
                        printerName,
                        lineas,
                        totalTexto,
                        fechaHora,
                        numeroFacturaTexto,
                        empleadoSeleccionado,
                        nombreCajero
                    );
                }

                productosEnVenta.Clear();
                ActualizarDataGrid();
                ActualizarTotal();
                BuscarProductoTextBox.Clear();
                BuscarProductoTextBox.Focus();

                MessageBox.Show($"El consumo fue registrado correctamente. Factura: {resultado.Data.Factura}");
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show(
                    "No se pudo conectar con POS.Api para registrar el consumo interno. Verifique que la API esté disponible.\n\nDetalle: " + ex.Message,
                    "API no disponible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (TaskCanceledException ex)
            {
                MessageBox.Show(
                    "La API tardó demasiado en responder al registrar el consumo interno.\n\nDetalle: " + ex.Message,
                    "API no disponible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (ApiAuthenticationException ex)
            {
                MessageBox.Show(
                    ex.Message + "\n\nInicie sesión nuevamente y vuelva a intentar el registro.",
                    "Sesión no válida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar el consumo interno: " + ex.Message);
            }
            finally
            {
                if (sender is Button botonFinal)
                    botonFinal.IsEnabled = true;
            }
        }


        private bool ValidarVenta()
        {
            if (productosEnVenta.Count == 0)
            {
                MessageBox.Show("Agregue al menos un producto antes de registrar el consumo.");
                return false;
            }

            if (ClienteComboBox.SelectedItem is not ComboBoxItem item || item.Tag == null)
            {
                MessageBox.Show("Seleccione un empleado/asociado activo antes de registrar el consumo.");
                return false;
            }

            string metodoPago = ObtenerMetodoPagoSeleccionado();
            if (metodoPago.Contains("SINPE", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(ComprobanteTextBox.Text))
            {
                MessageBox.Show("Ingrese el número de comprobante para registrar el pago por SINPE Móvil.");
                ComprobanteTextBox.Focus();
                return false;
            }

            return true;
        }

        [Obsolete("LEGACY: la API registra DetalleVenta dentro de la transacción. No usar en el flujo principal.", false)]
        private void InsertarDetalleVenta(SqlConnection connection, long facturaGenerada, ProductoVenta producto, SqlTransaction transaction)
        {
            string insertDetalleQuery = @"
                INSERT INTO DetalleVenta (factura, producto_id, cantidad, precio_unitario)
                VALUES (@factura, @producto_id, @cantidad, @precio_unitario)";
            using var cmdDetalle = new SqlCommand(insertDetalleQuery, connection, transaction);
            cmdDetalle.Parameters.AddWithValue("@factura", facturaGenerada);
            cmdDetalle.Parameters.AddWithValue("@producto_id", producto.IdProducto);
            cmdDetalle.Parameters.AddWithValue("@cantidad", producto.Cantidad);
            cmdDetalle.Parameters.AddWithValue("@precio_unitario", Convert.ToDecimal(producto.PrecioUnitario));
            cmdDetalle.ExecuteNonQuery();
        }

        [Obsolete("LEGACY: la API rebaja stock/vendido dentro de la transacción. No usar en el flujo principal.", false)]
        private void ActualizarStockProducto(SqlConnection connection, ProductoVenta producto, SqlTransaction transaction)
        {
            string updateStockQuery = @"
                UPDATE inventario
                SET stock = stock - @cantidad, vendido = vendido + @cantidad
                WHERE idProducto = @producto_id";
            using var cmdStock = new SqlCommand(updateStockQuery, connection, transaction);
            cmdStock.Parameters.AddWithValue("@cantidad", producto.Cantidad);
            cmdStock.Parameters.AddWithValue("@producto_id", producto.IdProducto);
            cmdStock.ExecuteNonQuery();
        }

        [Obsolete("LEGACY: la API debe actualizar saldo cuando aplique. No usar en el flujo principal.", false)]
        private void DescontarSaldoCliente(SqlConnection connection, int clienteId, double monto, SqlTransaction transaction)
        {
            string updateSaldoQuery = @"
                UPDATE cliente
                SET saldo = saldo - @monto
                WHERE idCliente = @cliente_id";

            using var command = new SqlCommand(updateSaldoQuery, connection, transaction);
            command.Parameters.AddWithValue("@monto", monto);
            command.Parameters.AddWithValue("@cliente_id", clienteId);
            command.ExecuteNonQuery();
        }

        [Obsolete("LEGACY: se mantiene por compatibilidad, el flujo API usa el Tag del ComboBox.", false)]
        private int ObtenerIdCliente(SqlConnection connection, string clienteSeleccionado)
        {
            if (ClienteComboBox.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                return Convert.ToInt32(item.Tag);
            }

            throw new Exception("No se pudo obtener el ID del empleado/asociado.");
        }

        private int ObtenerIdClienteSeleccionado()
        {
            if (ClienteComboBox.SelectedItem is ComboBoxItem item && item.Tag != null)
                return Convert.ToInt32(item.Tag);

            throw new Exception("No se pudo obtener el ID del empleado/asociado.");
        }

        private int ObtenerIdUsuarioActual()
        {
            return UserSession.IdUsuario;
        }

        private void VerVentas_Click(object sender, RoutedEventArgs e)
        {
            var ventasWindow = new VentasCrudWindow();
            ventasWindow.ShowDialog(); // o .Show()
            BuscarProductoTextBox.Focus();
        }

        private void ClienteComboBox_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (ClienteComboBox.SelectedItem is ComboBoxItem)
                {
                    BuscarProductoTextBox.Focus();
                    e.Handled = true;
                }

                return;
            }

            if (e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Tab || e.Key == Key.Escape)
                return;

            string texto = ClienteComboBox.Text;
            AplicarFiltroClientes(texto);
            ClienteComboBox.Text = texto;
            ClienteComboBox.IsDropDownOpen = true;
        }

        private void ClienteComboBox_DropDownOpened(object sender, EventArgs e)
        {
            AplicarFiltroClientes(ClienteComboBox.Text);
        }

        private void ClienteComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!filtrandoClientes && ClienteComboBox.SelectedItem is ComboBoxItem)
                BuscarProductoTextBox.Focus();
        }




        [Obsolete("LEGACY: acceso SQL directo no usado por el flujo API-first de consumos.", false)]
        private double ObtenerSaldoCliente(int clienteId)
        {
            ValidarSqlFallbackPermitido();
            using var connection = DBConnection.GetConnection();
            string query = "SELECT saldo FROM cliente WHERE idCliente = @id";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", clienteId);
            object resultado = command.ExecuteScalar();

            if (resultado is decimal dec)
                return Convert.ToDouble(dec);

            return Convert.ToDouble(resultado);
        }
        private void MetodoPagoComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            VoucherPanel.Visibility = Visibility.Collapsed;
            string metodoPago = ObtenerMetodoPagoSeleccionado();
            ComprobantePanel.Visibility = metodoPago.Contains("SINPE", StringComparison.OrdinalIgnoreCase)
                ? Visibility.Visible
                : Visibility.Collapsed;
            MontoPagadoPanel.Visibility = Visibility.Collapsed;
            VueltoPanel.Visibility = Visibility.Collapsed;
            VoucherTextBox.Clear();
            if (ComprobantePanel.Visibility != Visibility.Visible)
                ComprobanteTextBox.Clear();
            BuscarProductoTextBox.Focus();
        }

        private string ObtenerMetodoPagoSeleccionado()
        {
            return (MetodoPagoComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Consumo Interno";
        }



        private void CalcularVuelto(object sender, TextChangedEventArgs e)
        {
            VueltoTextBox.Text = "₡0.00";
        }
        private void VoucherTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
        }

        private void ComprobanteTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
        }


        [Obsolete("LEGACY: acceso SQL directo no usado por el flujo API-first de consumos.", false)]
        private void ActualizarSaldoCliente(int clienteId, double nuevoSaldo)
        {
            ValidarSqlFallbackPermitido();
            using var connection = DBConnection.GetConnection();
            string query = "UPDATE cliente SET saldo = @nuevoSaldo WHERE idCliente = @id";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@nuevoSaldo", nuevoSaldo);
            command.Parameters.AddWithValue("@id", clienteId);
            command.ExecuteNonQuery();
        }

        private void ActualizarVisualSaldoCliente()
        {
            SaldoClienteTextBlock.Text = "₡0.00";
            SaldoRestanteTextBlock.Text = "₡0.00";
        }

        private static void ValidarSqlFallbackPermitido()
        {
            if (!PermitirSqlFallback)
                throw new InvalidOperationException("El acceso SQL directo desde VentasPage está deshabilitado. Use POS.Api o habilite POS_WPF_ALLOW_SQL_FALLBACK=true solo en desarrollo.");
        }

        
        private void BtnVolver_Click(object sender, RoutedEventArgs e)
        {
            this.Close(); // Cierra la ventana actual
        }
        private void ProductosDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.Column.Header.ToString() == "Cantidad")
            {
                var producto = e.Row.Item as ProductoVenta;
                if (producto == null) return;

                if (e.EditingElement is TextBox textBox)
                {
                    if (!int.TryParse(textBox.Text, out int nuevaCantidad) || nuevaCantidad <= 0)
                    {
                        MessageBox.Show("La cantidad debe ser un número mayor que cero.");
                        textBox.Text = producto.Cantidad.ToString();
                        return;
                    }

                    if (nuevaCantidad > producto.StockDisponible)
                    {
                        MessageBox.Show($"No hay suficiente stock disponible. Máximo permitido: {producto.StockDisponible}");
                        textBox.Text = producto.StockDisponible.ToString();
                        return;
                    }

                    producto.Cantidad = nuevaCantidad;
                }
            }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                ActualizarTotal();
            }));
        }
        private void AbrirCajaDesdePOS58()
        {
            byte[] abrirCaja = new byte[] { 0x1B, 0x70, 0x00, 0x3C, 0x78 }; // Comando estándar ESC/POS
            bool ok = RawPrinterHelper.SendBytesToPrinter("POS-58", abrirCaja);
            if (!ok)
            {
                MessageBox.Show("No se pudo abrir la caja registradora.");
            }
        }

        private void ImprimirReciboCheckBox_Checked(object sender, RoutedEventArgs e)
        {

        }
    }

}
