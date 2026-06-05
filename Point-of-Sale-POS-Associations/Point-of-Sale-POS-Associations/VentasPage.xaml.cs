using PulperiaPOS.DataAccess;
using PulperiaPOS.Views;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

using System.Drawing.Printing;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;




namespace PulperiaPOS
{
    public partial class VentasPage : Window
    {
        private List<ProductoVenta> productosEnVenta = new();

        public VentasPage()
        {
            InitializeComponent();
            CargarClientes();
            ActualizarTotal();
            this.Loaded += VentasPage_Loaded;


        }
        private void CargarClientes()
        {
            ClienteComboBox.Items.Clear();

            try
            {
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
                    string etiqueta = string.IsNullOrWhiteSpace(codigo) ? nombre : $"{codigo} - {nombre}";
                    if (!string.IsNullOrWhiteSpace(departamento))
                        etiqueta += $" ({departamento})";

                    ClienteComboBox.Items.Add(new ComboBoxItem
                    {
                        Content = etiqueta,
                        Tag = id
                    });
                }

                ClienteComboBox.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar los empleados/asociados: {ex.Message}");
            }
        }

        private void CargarMetodoPago()
        {
            MetodoPagoComboBox.Items.Clear();
            MetodoPagoComboBox.Items.Add(new ComboBoxItem { Content = "Consumo Interno" });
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
            BuscarProductoTextBox.Focus(); // Coloca el foco en el textbox al abrir
        }

        private void AgregarProductoPorCodigo()
        {
            string textoBusqueda = BuscarProductoTextBox.Text.Trim();

            if (string.IsNullOrEmpty(textoBusqueda))
            {
                MessageBox.Show("Por favor ingrese un nombre o código de producto.");
                return;
            }

            try
            {
                using var connection = DBConnection.GetConnection();
                string query = "SELECT idProducto, nombre, precio, stock FROM inventario WHERE idProducto = @busqueda OR nombre LIKE @busquedaNombre";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@busqueda", textoBusqueda);
                command.Parameters.AddWithValue("@busquedaNombre", $"%{textoBusqueda}%");

                using var reader = command.ExecuteReader();
                if (reader.Read())
                {
                    int stock = Convert.ToInt32(reader["stock"]);
                    if (stock <= 0)
                    {
                        MessageBox.Show("El producto no tiene stock disponible.");
                        return;
                    }

                    string idProducto = reader["idProducto"].ToString();

                    var productoExistente = productosEnVenta.FirstOrDefault(p => p.IdProducto == idProducto);
                    if (productoExistente != null)
                    {
                        if (productoExistente.Cantidad + 1 > stock)
                        {
                            MessageBox.Show("No hay suficiente stock disponible para agregar otra unidad.");
                            return;
                        }

                        productoExistente.Cantidad += 1;
                    }
                    else
                    {
                        double precio = reader["precio"] is decimal dec ? Convert.ToDouble(dec) : Convert.ToDouble(reader["precio"]);

                        var producto = new ProductoVenta
                        {
                            IdProducto = idProducto,
                            Nombre = reader["nombre"].ToString(),
                            PrecioUnitario = precio,
                            Cantidad = 1,
                            StockDisponible = stock
                        };

                        productosEnVenta.Add(producto);
                    }

                    ActualizarDataGrid();
                    ActualizarTotal();
                    BuscarProductoTextBox.Clear();
                    BuscarProductoTextBox.Focus();
                }
                else
                {
                    MessageBox.Show("Producto no encontrado.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al buscar el producto: {ex.Message}\n{ex.StackTrace}");
            }
        }



        private void AgregarProducto_Click(object sender, RoutedEventArgs e)
        {
            string textoBusqueda = BuscarProductoTextBox.Text.Trim();

            if (string.IsNullOrEmpty(textoBusqueda))
            {
                MessageBox.Show("Por favor ingrese un nombre o código de producto.");
                return;
            }

            try
            {
                using var connection = DBConnection.GetConnection();
                string query = "SELECT idProducto, nombre, precio, stock FROM inventario WHERE idProducto = @busqueda OR nombre LIKE @busquedaNombre";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@busqueda", textoBusqueda);
                command.Parameters.AddWithValue("@busquedaNombre", $"%{textoBusqueda}%");

                using var reader = command.ExecuteReader();
                if (reader.Read())
                {
                    int stock = Convert.ToInt32(reader["stock"]);
                    if (stock <= 0)
                    {
                        MessageBox.Show("El producto no tiene stock disponible.");
                        return;
                    }

                    double precio = reader["precio"] is decimal dec ? Convert.ToDouble(dec) : Convert.ToDouble(reader["precio"]);

                    var producto = new ProductoVenta
                    {
                        IdProducto = reader["idProducto"].ToString(),
                        Nombre = reader["nombre"].ToString(),
                        PrecioUnitario = precio,
                        Cantidad = 1,
                        StockDisponible = stock
                    };

                    productosEnVenta.Add(producto);
                    ActualizarDataGrid();
                    ActualizarTotal();
                    BuscarProductoTextBox.Clear();
                    BuscarProductoTextBox.Focus();
                }
                else
                {
                    MessageBox.Show("Producto no encontrado.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al buscar el producto: {ex.Message}\n{ex.StackTrace}");
            }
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

        private void Pagar_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidarVenta()) return;

            string empleadoSeleccionado = (ClienteComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            const string metodoPagoSeleccionado = "Consumo Interno";
            double totalVenta = productosEnVenta.Sum(p => p.Subtotal);

            string numeroVoucher = "";
            string numeroComprobante = "";
            double montoPagado = 0;
            double vuelto = 0;

            if (MessageBox.Show($"¿Desea registrar este consumo interno por ₡{totalVenta:N2}?", "Confirmar consumo", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var connection = DBConnection.GetConnection())
                {
                    if (connection.State != System.Data.ConnectionState.Open)
                        throw new Exception("La conexión no está abierta.");

                    using (var transaction = connection.BeginTransaction())
                    {
                        int idCliente = ObtenerIdCliente(connection, empleadoSeleccionado);
                        int idUsuario = ObtenerIdUsuarioActual();

                        string insertVentaQuery = @"
                    INSERT INTO ventas 
                    (cliente_id, total, fecha, hora, usuario_id, metodo_pago, numero_voucher, numero_comprobante, monto_pagado, vuelto)
                    VALUES 
                    (@cliente_id, @total, @fecha, @hora, @usuario_id, @metodo_pago, @numero_voucher, @numero_comprobante, @monto_pagado, @vuelto);
                    SELECT SCOPE_IDENTITY();";

                        long facturaGenerada;
                        using (var cmdVenta = new SqlCommand(insertVentaQuery, connection, transaction))
                        {
                            cmdVenta.Parameters.AddWithValue("@cliente_id", idCliente);
                            cmdVenta.Parameters.AddWithValue("@total", totalVenta);
                            cmdVenta.Parameters.AddWithValue("@fecha", DateTime.Now.ToString("yyyy-MM-dd"));
                            cmdVenta.Parameters.AddWithValue("@hora", DateTime.Now.ToString("HH:mm:ss"));
                            cmdVenta.Parameters.AddWithValue("@usuario_id", idUsuario);
                            cmdVenta.Parameters.AddWithValue("@metodo_pago", metodoPagoSeleccionado);
                            cmdVenta.Parameters.AddWithValue("@numero_voucher", numeroVoucher);
                            cmdVenta.Parameters.AddWithValue("@numero_comprobante", numeroComprobante);
                            cmdVenta.Parameters.AddWithValue("@monto_pagado", montoPagado);
                            cmdVenta.Parameters.AddWithValue("@vuelto", vuelto);

                            object result = cmdVenta.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                                throw new Exception("No se pudo obtener el ID de la venta recién insertada.");

                            facturaGenerada = Convert.ToInt64(result);
                        }

                        foreach (var producto in productosEnVenta)
                        {
                            InsertarDetalleVenta(connection, facturaGenerada, producto, transaction);
                            ActualizarStockProducto(connection, producto, transaction);
                        }

                        transaction.Commit();

                        if (ImprimirReciboCheckBox != null && ImprimirReciboCheckBox.IsChecked == true)
                        {
                            var lineas = productosEnVenta
                                .Select(p => $"{p.Nombre} x{p.Cantidad} @ ₡{p.PrecioUnitario:N2} = ₡{p.Subtotal:N2}")
                                .ToList();
                            string totalTexto = $"₡{totalVenta:N2}";
                            string fechaHora = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                            string printerName = new PrinterSettings().PrinterName;
                            string numeroFacturaTexto = facturaGenerada.ToString();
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
                    }
                }

                MessageBox.Show("Consumo interno registrado correctamente.");
                
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar el consumo interno: " + ex.Message);
            }
        }


        private bool ValidarVenta()
        {
            if (productosEnVenta.Count == 0)
            {
                MessageBox.Show("No hay productos para registrar.");
                return false;
            }

            if (ClienteComboBox.SelectedItem is not ComboBoxItem item || item.Tag == null)
            {
                MessageBox.Show("Debe seleccionar un empleado/asociado antes de registrar el consumo.");
                return false;
            }

            return true;
        }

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

        private int ObtenerIdCliente(SqlConnection connection, string clienteSeleccionado)
        {
            if (ClienteComboBox.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                return Convert.ToInt32(item.Tag);
            }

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
        private void ClienteComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BuscarProductoTextBox.Focus();
        }




        private double ObtenerSaldoCliente(int clienteId)
        {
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
            ComprobantePanel.Visibility = Visibility.Collapsed;
            MontoPagadoPanel.Visibility = Visibility.Collapsed;
            VueltoPanel.Visibility = Visibility.Collapsed;
            VoucherTextBox.Clear();
            ComprobanteTextBox.Clear();
            BuscarProductoTextBox.Focus();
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


        private void ActualizarSaldoCliente(int clienteId, double nuevoSaldo)
        {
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
