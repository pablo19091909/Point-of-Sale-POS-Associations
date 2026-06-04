using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Data;
using System.Data.SqlClient;
using PulperiaPOS.DataAccess;

namespace PulperiaPOS
{
    public static class CajaHelper
    {
        public class TotalesCaja
        {
            public double Ventas { get; set; }
            public double Ingresos { get; set; }
            public double Retiros { get; set; }
            public double Cierres { get; set; }
            public double SinpeClientes { get; set; }

            public double TotalDisponible => Ventas + Ingresos - Retiros - Cierres;
        }

        public static double ObtenerDineroDisponible()
        {
            try
            {
                return ObtenerTotalesCaja().TotalDisponible;
            }
            catch
            {
                return 0;
            }
        }

        public static TotalesCaja ObtenerTotalesCaja()
        {
            var totales = new TotalesCaja();
            string fechaHoy = DateTime.Now.ToString("yyyy-MM-dd");

            try
            {
                using (var connection = DBConnection.GetConnection())
                {
                    // Ventas en efectivo
                    using (var cmd = new SqlCommand("SELECT SUM(total) FROM ventas WHERE fecha = @fecha AND LOWER(metodo_pago) = 'efectivo'", connection))
                    {
                        cmd.Parameters.AddWithValue("@fecha", fechaHoy);
                        var result = cmd.ExecuteScalar();
                        totales.Ventas = result != DBNull.Value ? Convert.ToDouble(result) : 0;
                    }

                    // Retiros
                    using (var cmd = new SqlCommand("SELECT SUM(monto) FROM retiro_caja WHERE fecha = @fecha", connection))
                    {
                        cmd.Parameters.AddWithValue("@fecha", fechaHoy);
                        var result = cmd.ExecuteScalar();
                        totales.Retiros = result != DBNull.Value ? Convert.ToDouble(result) : 0;
                    }

                    // Cierres
                    using (var cmd = new SqlCommand("SELECT SUM(total_efectivo) FROM cierre_caja WHERE fecha = @fecha", connection))
                    {
                        cmd.Parameters.AddWithValue("@fecha", fechaHoy);
                        var result = cmd.ExecuteScalar();
                        totales.Cierres = result != DBNull.Value ? Convert.ToDouble(result) : 0;
                    }

                    // Ingresos manuales
                    using (var cmd = new SqlCommand("SELECT SUM(monto) FROM ingreso_caja WHERE fecha = @fecha", connection))
                    {
                        cmd.Parameters.AddWithValue("@fecha", fechaHoy);
                        var result = cmd.ExecuteScalar();
                        totales.Ingresos = result != DBNull.Value ? Convert.ToDouble(result) : 0;
                    }

                    // SINPE clientes
                    using (var cmd = new SqlCommand("SELECT SUM(saldo) FROM cliente WHERE comprobante IS NOT NULL AND CONVERT(DATE, fecha_carga_saldo) = @fecha", connection))
                    {
                        cmd.Parameters.AddWithValue("@fecha", fechaHoy);
                        var result = cmd.ExecuteScalar();
                        totales.SinpeClientes = result != DBNull.Value ? Convert.ToDouble(result) : 0;
                    }
                }

                return totales;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al obtener totales de caja: " + ex.Message);
                return totales;
            }
        }
    }
}