using PulperiaPOS.DataAccess;
using System;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace PulperiaPOS
{
    public partial class ClientePage : Window
    {
        private readonly ObservableCollection<Cliente> clientes = new();

        public ClientePage()
        {
            InitializeComponent();
            CargarClientes();

            if (UserSession.RolUsuario == "Anfitrion")
            {
                BtnAgregar.Visibility = Visibility.Collapsed;
                BtnEditar.Visibility = Visibility.Collapsed;
                BtnEliminar.Visibility = Visibility.Collapsed;
            }
        }

        private void CargarClientes()
        {
            clientes.Clear();
            using var conn = DBConnection.GetConnection();
            using var cmd = new SqlCommand(ConsultaClientesBase() + " ORDER BY nombre", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                clientes.Add(LeerCliente(reader));

            dataGridClientes.ItemsSource = clientes;
        }

        private static string ConsultaClientesBase()
        {
            return @"
                SELECT
                    idCliente, nombre, saldo, comprobante, codigo_empleado, cedula,
                    departamento, puesto, correo, telefono, estado_empleado,
                    fecha_ingreso, observaciones, limite_consumo
                FROM cliente";
        }

        private static Cliente LeerCliente(SqlDataReader reader)
        {
            return new Cliente
            {
                idCliente = Convert.ToInt32(reader["idCliente"]),
                nombre = reader["nombre"]?.ToString() ?? string.Empty,
                saldo = reader["saldo"] == DBNull.Value ? 0 : Convert.ToDouble(reader["saldo"]),
                comprobante = reader["comprobante"]?.ToString() ?? string.Empty,
                codigo_empleado = reader["codigo_empleado"]?.ToString() ?? string.Empty,
                cedula = reader["cedula"]?.ToString() ?? string.Empty,
                departamento = reader["departamento"]?.ToString() ?? string.Empty,
                puesto = reader["puesto"]?.ToString() ?? string.Empty,
                correo = reader["correo"]?.ToString() ?? string.Empty,
                telefono = reader["telefono"]?.ToString() ?? string.Empty,
                estado_empleado = reader["estado_empleado"]?.ToString() ?? "Activo",
                fecha_ingreso = reader["fecha_ingreso"] == DBNull.Value ? null : Convert.ToDateTime(reader["fecha_ingreso"]),
                observaciones = reader["observaciones"]?.ToString() ?? string.Empty,
                limite_consumo = reader["limite_consumo"] == DBNull.Value ? null : Convert.ToDecimal(reader["limite_consumo"])
            };
        }

        private void BtnAgregar_Click(object sender, RoutedEventArgs e)
        {
            var form = new ClienteForm();
            if (form.ShowDialog() == true)
                CargarClientes();
        }

        private void BtnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridClientes.SelectedItem is Cliente seleccionado)
            {
                var form = new ClienteForm(seleccionado);
                if (form.ShowDialog() == true)
                    CargarClientes();
            }
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridClientes.SelectedItem is not Cliente seleccionado)
                return;

            var result = MessageBox.Show("Deseas eliminar este empleado/asociado?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
                return;

            using var conn = DBConnection.GetConnection();

            using (var cmdCheckVentas = new SqlCommand("SELECT COUNT(*) FROM ventas WHERE cliente_id = @id", conn))
            {
                cmdCheckVentas.Parameters.AddWithValue("@id", seleccionado.idCliente);
                int ventasRelacionadas = (int)cmdCheckVentas.ExecuteScalar();
                if (ventasRelacionadas > 0)
                {
                    MessageBox.Show("No se puede eliminar el empleado/asociado porque tiene consumos registrados.", "Operacion bloqueada", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            using (var cmdCheckSaldo = new SqlCommand("SELECT COUNT(*) FROM saldo_liberado WHERE idCliente = @id", conn))
            {
                cmdCheckSaldo.Parameters.AddWithValue("@id", seleccionado.idCliente);
                int saldosRelacionados = (int)cmdCheckSaldo.ExecuteScalar();
                if (saldosRelacionados > 0)
                {
                    MessageBox.Show("No se puede eliminar el empleado/asociado porque tiene registros en el historial de saldo liberado.", "Operacion bloqueada", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            using (var cmd = new SqlCommand("DELETE FROM cliente WHERE idCliente = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", seleccionado.idCliente);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("Empleado/asociado eliminado correctamente.");
            CargarClientes();
        }

        private void BtnBuscar_Click(object sender, RoutedEventArgs e)
        {
            string textoBuscar = txtBuscar.Text.Trim().ToLower();
            if (string.IsNullOrWhiteSpace(textoBuscar))
            {
                CargarClientes();
                return;
            }

            clientes.Clear();
            using var conn = DBConnection.GetConnection();
            using var cmd = new SqlCommand(ConsultaClientesBase() + @"
                WHERE LOWER(nombre) LIKE @busqueda
                   OR LOWER(COALESCE(codigo_empleado, '')) LIKE @busqueda
                   OR LOWER(COALESCE(cedula, '')) LIKE @busqueda
                   OR LOWER(COALESCE(departamento, '')) LIKE @busqueda
                ORDER BY nombre", conn);

            cmd.Parameters.AddWithValue("@busqueda", $"%{textoBuscar}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                clientes.Add(LeerCliente(reader));

            if (clientes.Count == 0)
                MessageBox.Show("No se encontraron empleados/asociados con ese criterio.");
        }

        private void BtnVolver_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnLiberarSaldo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Cliente cliente)
            {
                if (cliente.saldo <= 0)
                {
                    MessageBox.Show("Este empleado/asociado no tiene saldo para liberar.");
                    return;
                }

                var confirm = MessageBox.Show($"Deseas liberar {cliente.saldo:N2} del empleado/asociado '{cliente.nombre}' a favor del punto de venta?",
                                              "Confirmar Liberacion",
                                              MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;

                string fecha = DateTime.Now.ToString("yyyy-MM-dd");
                string motivo = $"Saldo no utilizado por el empleado/asociado {cliente.nombre}";

                using var conn = DBConnection.GetConnection();
                using var trans = conn.BeginTransaction();

                try
                {
                    var insertCmd = new SqlCommand(@"
                        INSERT INTO saldo_liberado (idCliente, monto, fecha, motivo)
                        VALUES (@idCliente, @monto, @fecha, @motivo);", conn, trans);
                    insertCmd.Parameters.AddWithValue("@idCliente", cliente.idCliente);
                    insertCmd.Parameters.AddWithValue("@monto", cliente.saldo);
                    insertCmd.Parameters.AddWithValue("@fecha", fecha);
                    insertCmd.Parameters.AddWithValue("@motivo", motivo);
                    insertCmd.ExecuteNonQuery();

                    var updateCmd = new SqlCommand("UPDATE cliente SET saldo = 0 WHERE idCliente = @id", conn, trans);
                    updateCmd.Parameters.AddWithValue("@id", cliente.idCliente);
                    updateCmd.ExecuteNonQuery();

                    trans.Commit();

                    MessageBox.Show("Saldo liberado correctamente.");
                    CargarClientes();
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    MessageBox.Show("Error al liberar saldo: " + ex.Message);
                }
            }
        }

        private void BtnHistorialLiberaciones_Click(object sender, RoutedEventArgs e)
        {
            var historial = new SaldoLiberadoPage();
            historial.ShowDialog();
        }
    }
}
