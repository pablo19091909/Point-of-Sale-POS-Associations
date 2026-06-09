using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net.Http;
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
using PulperiaPOS.ApiClients;
using PulperiaPOS.DataAccess;

namespace PulperiaPOS
{
    /// <summary>
    /// Lógica de interacción para LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            txtUsuario.Focus();
        }

        private void TxtContrasena_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnIngresar_Click(sender, e);
                e.Handled = true;
            }
        }

        private async void BtnIngresar_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string contrasena = txtContrasena.Password;

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(contrasena))
            {
                MessageBox.Show("Ingrese usuario y contraseña para continuar.", "Datos requeridos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (sender is Button boton)
                boton.IsEnabled = false;

            try
            {
                var authClient = new AuthApiClient();
                var result = await authClient.LoginAsync(usuario, contrasena);

                if (result?.Success != true || result.Data == null)
                {
                    MessageBox.Show(
                        result?.Message ?? "Usuario o contraseña incorrectos. Verifique los datos e intente nuevamente.",
                        "Inicio de sesión",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                UserSession.IdUsuario = result.Data.IdUsuario;
                UserSession.NombreUsuario = result.Data.Nombre;
                UserSession.RolUsuario = result.Data.Rol;

                AbrirVentanaSegunRol(result.Data.Rol, result.Data.Nombre);
            }
            catch (HttpRequestException ex)
            {
                ApiSession.Clear();
                MessageBox.Show(
                    "No se pudo conectar con POS.Api. Verifique que la API esté abierta y que POS_API_BASE_URL apunte a la URL correcta.\n\nDetalle: " + ex.Message,
                    "API no disponible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (TaskCanceledException ex)
            {
                ApiSession.Clear();
                MessageBox.Show(
                    "La API tardó demasiado en responder. Verifique la conexión e intente nuevamente.\n\nDetalle: " + ex.Message,
                    "API no disponible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                ApiSession.Clear();
                MessageBox.Show(
                    "No se pudo iniciar sesión desde la API.\n\nDetalle: " + ex.Message,
                    "Inicio de sesión",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                if (sender is Button botonFinal)
                    botonFinal.IsEnabled = true;
            }
        }

        private void AbrirVentanaSegunRol(string rol, string nombre)
        {
            if (rol == "Administrador")
            {
                var ventanaAdmin = new VentanaAdministrador(nombre);
                ventanaAdmin.Show();
                Close();
            }
            else if (rol == "Anfitrion")
            {
                var ventanaAnfitrion = new VentanaAnfitrion(nombre);
                ventanaAnfitrion.Show();
                Close();
            }
            else
            {
                ApiSession.Clear();
                UserSession.IdUsuario = 0;
                UserSession.NombreUsuario = string.Empty;
                UserSession.RolUsuario = string.Empty;
                MessageBox.Show("El usuario no tiene un rol válido para ingresar al sistema.", "Inicio de sesión", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Fallback SQL legado conservado temporalmente para desarrollo; el flujo principal usa POS.Api.
        private (int id, string rol, string nombre) ObtenerDatosUsuario(string usuario, string contrasena)
        {
            try
            {
                string hash = Seguridad.HashContrasena(contrasena);

                using var conn = DBConnection.GetConnection();
                using var cmd = new SqlCommand("SELECT idUsuario, rol, nombre FROM usuario WHERE nombre = @usuario AND contrasena = @contrasena", conn);
                cmd.Parameters.AddWithValue("@usuario", usuario);
                cmd.Parameters.AddWithValue("@contrasena", hash);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    return (
                        reader.GetInt32(0),               // idUsuario
                        reader["rol"].ToString(),         // rol
                        reader["nombre"].ToString()       // nombre
                    );
                }
                else
                {
                    return (0, string.Empty, string.Empty);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo verificar el acceso. Revise la conexión e intente nuevamente.\n\nDetalle: " + ex.Message);
                return (0, string.Empty, string.Empty);
            }
        }

    }
}
