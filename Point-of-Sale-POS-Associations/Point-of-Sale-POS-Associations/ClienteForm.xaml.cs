using PulperiaPOS.DataAccess;
using System;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace PulperiaPOS
{
    public partial class ClienteForm : Window
    {
        private Cliente? clienteActual;
        private bool esEdicion;

        public ClienteForm()
        {
            InitializeComponent();
            esEdicion = false;
            cmbEstado.SelectedIndex = 0;
            txtSaldo.Text = "0.00";
        }

        public ClienteForm(Cliente cliente) : this()
        {
            clienteActual = cliente;
            esEdicion = true;

            txtCodigoEmpleado.Text = cliente.codigo_empleado;
            txtNombre.Text = cliente.nombre;
            txtCedula.Text = cliente.cedula;
            txtDepartamento.Text = cliente.departamento;
            txtPuesto.Text = cliente.puesto;
            txtCorreo.Text = cliente.correo;
            txtTelefono.Text = cliente.telefono;
            txtLimiteConsumo.Text = cliente.limite_consumo?.ToString("F2") ?? string.Empty;
            txtSaldo.Text = cliente.saldo.ToString("F2");
            txtObservaciones.Text = cliente.observaciones;
            txtComprobante.Text = cliente.comprobante;
            dpFechaIngreso.SelectedDate = cliente.fecha_ingreso;
            SeleccionarEstado(cliente.estado_empleado);
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            string codigoEmpleado = txtCodigoEmpleado.Text.Trim();
            string nombre = txtNombre.Text.Trim();
            string cedula = txtCedula.Text.Trim();
            string departamento = txtDepartamento.Text.Trim();
            string puesto = txtPuesto.Text.Trim();
            string correo = txtCorreo.Text.Trim();
            string telefono = txtTelefono.Text.Trim();
            string observaciones = txtObservaciones.Text.Trim();
            string estado = ObtenerEstadoSeleccionado();
            string comprobante = string.IsNullOrWhiteSpace(txtComprobante.Text)
                ? codigoEmpleado
                : txtComprobante.Text.Trim();

            if (string.IsNullOrWhiteSpace(codigoEmpleado))
            {
                MessageBox.Show("Debe ingresar un codigo de empleado/asociado.");
                return;
            }

            if (string.IsNullOrWhiteSpace(nombre))
            {
                MessageBox.Show("Debe ingresar el nombre del empleado/asociado.");
                return;
            }

            if (estado != "Activo" && estado != "Inactivo")
            {
                MessageBox.Show("El estado debe ser Activo o Inactivo.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(correo) && !Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                MessageBox.Show("Ingrese un correo valido o deje el campo vacio.");
                return;
            }

            double saldo = ObtenerSaldoLegadoSeguro();

            decimal? limiteConsumo = null;
            if (!string.IsNullOrWhiteSpace(txtLimiteConsumo.Text))
            {
                if (!decimal.TryParse(txtLimiteConsumo.Text, out decimal limite) || limite < 0)
                {
                    MessageBox.Show("Por favor ingrese un limite de consumo valido o deje el campo vacio.");
                    return;
                }

                limiteConsumo = limite;
            }

            using var conn = DBConnection.GetConnection();
            if (ExisteCodigoDuplicado(conn, codigoEmpleado))
            {
                MessageBox.Show("Ya existe un empleado/asociado con ese codigo.");
                return;
            }

            string? fechaCarga = string.IsNullOrWhiteSpace(comprobante)
                ? null
                : DateTime.Now.ToString("yyyy-MM-dd");

            if (esEdicion)
            {
                using var cmd = new SqlCommand(@"
                    UPDATE cliente
                    SET nombre = @nombre,
                        saldo = @saldo,
                        comprobante = @comprobante,
                        fecha_carga_saldo = @fecha,
                        codigo_empleado = @codigo_empleado,
                        cedula = @cedula,
                        departamento = @departamento,
                        puesto = @puesto,
                        correo = @correo,
                        telefono = @telefono,
                        estado_empleado = @estado_empleado,
                        fecha_ingreso = @fecha_ingreso,
                        observaciones = @observaciones,
                        limite_consumo = @limite_consumo
                    WHERE idCliente = @id", conn);

                AgregarParametros(cmd, nombre, saldo, comprobante, fechaCarga, codigoEmpleado, cedula,
                    departamento, puesto, correo, telefono, estado, dpFechaIngreso.SelectedDate,
                    observaciones, limiteConsumo);
                cmd.Parameters.AddWithValue("@id", clienteActual!.idCliente);
                cmd.ExecuteNonQuery();
            }
            else
            {
                using var cmd = new SqlCommand(@"
                    INSERT INTO cliente
                        (nombre, saldo, comprobante, fecha_carga_saldo, codigo_empleado,
                         cedula, departamento, puesto, correo, telefono, estado_empleado,
                         fecha_ingreso, observaciones, limite_consumo)
                    VALUES
                        (@nombre, @saldo, @comprobante, @fecha, @codigo_empleado,
                         @cedula, @departamento, @puesto, @correo, @telefono, @estado_empleado,
                         @fecha_ingreso, @observaciones, @limite_consumo)", conn);

                AgregarParametros(cmd, nombre, saldo, comprobante, fechaCarga, codigoEmpleado, cedula,
                    departamento, puesto, correo, telefono, estado, dpFechaIngreso.SelectedDate,
                    observaciones, limiteConsumo);
                cmd.ExecuteNonQuery();
            }

            DialogResult = true;
            Close();
        }

        private bool ExisteCodigoDuplicado(SqlConnection conn, string codigoEmpleado)
        {
            using var cmd = new SqlCommand(@"
                SELECT COUNT(*)
                FROM cliente
                WHERE codigo_empleado = @codigo
                  AND (@idActual = 0 OR idCliente <> @idActual)", conn);

            cmd.Parameters.AddWithValue("@codigo", codigoEmpleado);
            cmd.Parameters.AddWithValue("@idActual", esEdicion ? clienteActual!.idCliente : 0);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        private static void AgregarParametros(
            SqlCommand cmd,
            string nombre,
            double saldo,
            string comprobante,
            string? fechaCarga,
            string codigoEmpleado,
            string cedula,
            string departamento,
            string puesto,
            string correo,
            string telefono,
            string estado,
            DateTime? fechaIngreso,
            string observaciones,
            decimal? limiteConsumo)
        {
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@saldo", saldo);
            cmd.Parameters.AddWithValue("@comprobante", comprobante);
            cmd.Parameters.AddWithValue("@fecha", (object?)fechaCarga ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@codigo_empleado", codigoEmpleado);
            cmd.Parameters.AddWithValue("@cedula", string.IsNullOrWhiteSpace(cedula) ? DBNull.Value : cedula);
            cmd.Parameters.AddWithValue("@departamento", string.IsNullOrWhiteSpace(departamento) ? DBNull.Value : departamento);
            cmd.Parameters.AddWithValue("@puesto", string.IsNullOrWhiteSpace(puesto) ? DBNull.Value : puesto);
            cmd.Parameters.AddWithValue("@correo", string.IsNullOrWhiteSpace(correo) ? DBNull.Value : correo);
            cmd.Parameters.AddWithValue("@telefono", string.IsNullOrWhiteSpace(telefono) ? DBNull.Value : telefono);
            cmd.Parameters.AddWithValue("@estado_empleado", estado);
            cmd.Parameters.AddWithValue("@fecha_ingreso", fechaIngreso.HasValue ? fechaIngreso.Value.Date : DBNull.Value);
            cmd.Parameters.AddWithValue("@observaciones", string.IsNullOrWhiteSpace(observaciones) ? DBNull.Value : observaciones);
            cmd.Parameters.AddWithValue("@limite_consumo", limiteConsumo.HasValue ? limiteConsumo.Value : DBNull.Value);
        }

        private double ObtenerSaldoLegadoSeguro()
        {
            if (double.TryParse(txtSaldo.Text, out double saldo) && saldo >= 0)
                return saldo;

            return esEdicion ? clienteActual?.saldo ?? 0 : 0;
        }

        private string ObtenerEstadoSeleccionado()
        {
            return (cmbEstado.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Activo";
        }

        private void SeleccionarEstado(string estado)
        {
            cmbEstado.SelectedIndex = estado == "Inactivo" ? 1 : 0;
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnVolver_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
