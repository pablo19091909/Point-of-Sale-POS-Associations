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
        public string nombre { get; set; }
        public double saldo { get; set; }
        public string comprobante { get; set; }
    }
}
