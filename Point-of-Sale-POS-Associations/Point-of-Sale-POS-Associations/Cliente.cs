using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PulperiaPOS
{
    public class Cliente
    {
        public int idCliente { get; set; }
        public string nombre { get; set; } = string.Empty;
        public double saldo { get; set; }
        public string comprobante { get; set; } = string.Empty;
        public string codigo_empleado { get; set; } = string.Empty;
        public string cedula { get; set; } = string.Empty;
        public string departamento { get; set; } = string.Empty;
        public string puesto { get; set; } = string.Empty;
        public string correo { get; set; } = string.Empty;
        public string telefono { get; set; } = string.Empty;
        public string estado_empleado { get; set; } = "Activo";
        public DateTime? fecha_ingreso { get; set; }
        public string observaciones { get; set; } = string.Empty;
        public decimal? limite_consumo { get; set; }
    }
}
