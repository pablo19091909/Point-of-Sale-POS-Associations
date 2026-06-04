using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Data.SqlClient;
using PulperiaPOS.DataAccess;


namespace PulperiaPOS
{
    /// <summary>
    /// Lógica de interacción para ProductoForm.xaml
    /// </summary>
    public partial class ProductoForm : Window
    {
        private Producto productoEditado;

        public ProductoForm(Producto producto = null)
        {
            InitializeComponent();
            if (producto != null)
            {
                productoEditado = producto;
                txtProductoID.Text = producto.idProducto;
                txtProductoID.IsEnabled = false;
                txtNombre.Text = producto.nombre;
                txtProveedor.Text = producto.proveedor;
                txtCosto.Text = producto.costo.ToString("F2");
                txtPrecio.Text = producto.precio.ToString("F2");
                txtStock.Text = producto.stock.ToString();
                txtVendido.Text = producto.vendido.ToString();
            }
            sliderGanancia.Value = 30;
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            // Validación y conversión a decimal
            if (!decimal.TryParse(txtCosto.Text, out decimal costo) ||
                !decimal.TryParse(txtPrecio.Text, out decimal precio) ||
                !int.TryParse(txtStock.Text, out int stock))
            {
                MessageBox.Show("Asegúrese de ingresar valores numéricos válidos para Costo, Precio y Stock.",
                    "Error de formato", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int vendido = 0;
            if (!string.IsNullOrWhiteSpace(txtVendido.Text))
            {
                if (!int.TryParse(txtVendido.Text, out vendido))
                {
                    MessageBox.Show("El campo 'Vendido' debe ser un número entero.", "Error de formato",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            using var conn = DBConnection.GetConnection();

            if (productoEditado == null)
            {
                var checkID = new SqlCommand("SELECT COUNT(*) FROM inventario WHERE idProducto = @id", conn);
                checkID.Parameters.AddWithValue("@id", txtProductoID.Text.Trim());
                int existeID = Convert.ToInt32(checkID.ExecuteScalar());
                if (existeID > 0)
                {
                    MessageBox.Show("Ya existe un producto con ese ID (Código de Barras).", "Duplicado",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var cmd = new SqlCommand(@"INSERT INTO inventario 
                (idProducto, nombre, proveedor, costo, precio, stock, vendido)
                VALUES (@id, @n, @p, @c, @pr, @s, @v)", conn);
                cmd.Parameters.AddWithValue("@id", txtProductoID.Text.Trim());
                cmd.Parameters.AddWithValue("@n", txtNombre.Text.Trim());
                cmd.Parameters.AddWithValue("@p", txtProveedor.Text.Trim());
                cmd.Parameters.AddWithValue("@c", costo);
                cmd.Parameters.AddWithValue("@pr", precio);
                cmd.Parameters.AddWithValue("@s", stock);
                cmd.Parameters.AddWithValue("@v", vendido);
                cmd.ExecuteNonQuery();
            }
            else
            {
                var cmd = new SqlCommand(@"UPDATE inventario 
                SET nombre = @n, proveedor = @p, costo = @c, precio = @pr, stock = @s, vendido = @v 
                WHERE idProducto = @id", conn);
                cmd.Parameters.AddWithValue("@n", txtNombre.Text.Trim());
                cmd.Parameters.AddWithValue("@p", txtProveedor.Text.Trim());
                cmd.Parameters.AddWithValue("@c", costo);
                cmd.Parameters.AddWithValue("@pr", precio);
                cmd.Parameters.AddWithValue("@s", stock);
                cmd.Parameters.AddWithValue("@v", vendido);
                cmd.Parameters.AddWithValue("@id", productoEditado.idProducto);
                cmd.ExecuteNonQuery();
            }

            MessageBox.Show("Producto guardado correctamente.");
            this.DialogResult = true;
            this.Close();
        }



        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
        private void sliderGanancia_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (lblGananciaSeleccionada == null || txtCosto == null || txtPrecio == null)
                return;

            int ganancia = (int)sliderGanancia.Value;
            lblGananciaSeleccionada.Text = $"{ganancia}%";

            if (decimal.TryParse(txtCosto.Text, out decimal costo))
            {
                decimal precio = costo + (costo * ganancia / 100);
                txtPrecio.Text = Math.Round(precio, 2).ToString("F2");
            }
        }


        private void txtCosto_TextChanged(object sender, TextChangedEventArgs e)
        {
            ActualizarPrecio();
        }

        private void ActualizarPrecio()
        {
            if (decimal.TryParse(txtCosto.Text, out decimal costo))
            {
                decimal porcentaje = (decimal)sliderGanancia.Value / 100;
                decimal precioCalculado = costo * (1 + porcentaje);
                txtPrecio.Text = precioCalculado.ToString("F2");
            }
            else
            {
                txtPrecio.Text = "";
            }
        }

    }
}