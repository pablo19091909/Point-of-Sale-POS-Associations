using PulperiaPOS.DataAccess;
using System;
using System.Data;
using System.Data.SqlClient;

namespace PulperiaPOS.Services
{
    public class CorteConsumoService
    {
        public DataTable ObtenerConsumosPendientes(DateTime fechaInicio, DateTime fechaFin)
        {
            using var connection = DBConnection.GetConnection();
            using var command = new SqlCommand(@"
                SELECT
                    v.cliente_id AS idCliente,
                    COALESCE(c.nombre, 'Empleado no disponible') AS empleado,
                    COUNT(*) AS cantidadConsumos,
                    SUM(CAST(v.total AS DECIMAL(18,2))) AS totalEmpleado
                FROM dbo.ventas v
                LEFT JOIN dbo.cliente c ON c.idCliente = v.cliente_id
                WHERE v.metodo_pago = N'Consumo Interno'
                  AND (v.estado_corte = N'Pendiente' OR v.idCorte IS NULL)
                  AND v.idCorte IS NULL
                  AND v.fecha >= @fechaInicio
                  AND v.fecha <= @fechaFin
                GROUP BY v.cliente_id, c.nombre
                ORDER BY c.nombre;", connection);

            command.Parameters.AddWithValue("@fechaInicio", fechaInicio.Date);
            command.Parameters.AddWithValue("@fechaFin", fechaFin.Date);

            return Fill(command);
        }

        public int CrearCorte(DateTime fechaInicio, DateTime fechaFin, int usuarioId, string observaciones)
        {
            using var connection = DBConnection.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                int idCorte;
                using (var command = new SqlCommand(@"
                    INSERT INTO dbo.CorteConsumo
                        (fechaInicio, fechaFin, estado, creadoPorUsuarioId, observaciones, totalCorte)
                    OUTPUT INSERTED.idCorte
                    VALUES
                        (@fechaInicio, @fechaFin, N'Abierto', @usuarioId, @observaciones, 0);", connection, transaction))
                {
                    command.Parameters.AddWithValue("@fechaInicio", fechaInicio.Date);
                    command.Parameters.AddWithValue("@fechaFin", fechaFin.Date);
                    command.Parameters.AddWithValue("@usuarioId", usuarioId > 0 ? usuarioId : DBNull.Value);
                    command.Parameters.AddWithValue("@observaciones", string.IsNullOrWhiteSpace(observaciones) ? DBNull.Value : observaciones.Trim());
                    idCorte = Convert.ToInt32(command.ExecuteScalar());
                }

                int ventasIncluidas;
                using (var command = new SqlCommand(@"
                    UPDATE dbo.ventas
                    SET idCorte = @idCorte,
                        estado_corte = N'Incluido',
                        fecha_corte = GETDATE()
                    WHERE metodo_pago = N'Consumo Interno'
                      AND (estado_corte = N'Pendiente' OR idCorte IS NULL)
                      AND idCorte IS NULL
                      AND fecha >= @fechaInicio
                      AND fecha <= @fechaFin;", connection, transaction))
                {
                    command.Parameters.AddWithValue("@idCorte", idCorte);
                    command.Parameters.AddWithValue("@fechaInicio", fechaInicio.Date);
                    command.Parameters.AddWithValue("@fechaFin", fechaFin.Date);
                    ventasIncluidas = command.ExecuteNonQuery();
                }

                if (ventasIncluidas == 0)
                    throw new InvalidOperationException("No hay consumos internos pendientes para el rango seleccionado.");

                using (var command = new SqlCommand(@"
                    UPDATE dbo.CorteConsumo
                    SET totalCorte = (
                        SELECT COALESCE(SUM(CAST(total AS DECIMAL(18,2))), 0)
                        FROM dbo.ventas
                        WHERE idCorte = @idCorte
                    )
                    WHERE idCorte = @idCorte;", connection, transaction))
                {
                    command.Parameters.AddWithValue("@idCorte", idCorte);
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
                return idCorte;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public DataTable ObtenerCortes()
        {
            using var connection = DBConnection.GetConnection();
            using var command = new SqlCommand(@"
                SELECT
                    cc.idCorte,
                    cc.fechaInicio,
                    cc.fechaFin,
                    cc.estado,
                    cc.totalCorte,
                    cc.fechaCreacion,
                    COALESCE(u.nombre, 'Usuario no disponible') AS creadoPor,
                    cc.observaciones
                FROM dbo.CorteConsumo cc
                LEFT JOIN dbo.usuario u ON u.idUsuario = cc.creadoPorUsuarioId
                ORDER BY cc.idCorte DESC;", connection);

            return Fill(command);
        }

        public DataTable ObtenerResumenCorte(int idCorte)
        {
            using var connection = DBConnection.GetConnection();
            using var command = new SqlCommand(@"
                SELECT
                    v.cliente_id AS idCliente,
                    COALESCE(c.nombre, 'Empleado no disponible') AS empleado,
                    COUNT(*) AS cantidadConsumos,
                    SUM(CAST(v.total AS DECIMAL(18,2))) AS totalEmpleado
                FROM dbo.ventas v
                LEFT JOIN dbo.cliente c ON c.idCliente = v.cliente_id
                WHERE v.idCorte = @idCorte
                GROUP BY v.cliente_id, c.nombre
                ORDER BY c.nombre;", connection);

            command.Parameters.AddWithValue("@idCorte", idCorte);
            return Fill(command);
        }

        public DataTable ObtenerDetalleCorte(int idCorte)
        {
            using var connection = DBConnection.GetConnection();
            using var command = new SqlCommand(@"
                SELECT
                    v.factura,
                    v.fecha,
                    v.hora,
                    COALESCE(c.nombre, 'Empleado no disponible') AS empleado,
                    i.nombre AS producto,
                    dv.cantidad,
                    dv.precio_unitario,
                    CAST(dv.cantidad * dv.precio_unitario AS DECIMAL(18,2)) AS subtotal,
                    v.total AS totalConsumo
                FROM dbo.ventas v
                INNER JOIN dbo.DetalleVenta dv ON dv.factura = v.factura
                INNER JOIN dbo.inventario i ON i.idProducto = dv.producto_id
                LEFT JOIN dbo.cliente c ON c.idCliente = v.cliente_id
                WHERE v.idCorte = @idCorte
                ORDER BY c.nombre, v.fecha, v.hora, v.factura;", connection);

            command.Parameters.AddWithValue("@idCorte", idCorte);
            return Fill(command);
        }

        public DataTable ObtenerResumenDeduccionPorCorte(int idCorte)
        {
            using var connection = DBConnection.GetConnection();
            using var command = new SqlCommand(@"
                SELECT
                    cc.idCorte,
                    cc.fechaInicio,
                    cc.fechaFin,
                    cc.estado AS estadoCorte,
                    v.cliente_id AS idCliente,
                    COALESCE(NULLIF(c.codigo_empleado, ''), c.comprobante, '') AS codigoEmpleado,
                    COALESCE(c.nombre, 'Empleado no disponible') AS nombreEmpleado,
                    COALESCE(c.departamento, '') AS departamento,
                    COALESCE(c.puesto, '') AS puesto,
                    COUNT(*) AS cantidadConsumos,
                    SUM(CAST(v.total AS DECIMAL(18,2))) AS totalConsumido
                FROM dbo.CorteConsumo cc
                INNER JOIN dbo.ventas v ON v.idCorte = cc.idCorte
                LEFT JOIN dbo.cliente c ON c.idCliente = v.cliente_id
                WHERE cc.idCorte = @idCorte
                  AND ISNULL(v.estado_corte, N'Pendiente') <> N'Anulado'
                GROUP BY
                    cc.idCorte,
                    cc.fechaInicio,
                    cc.fechaFin,
                    cc.estado,
                    v.cliente_id,
                    c.codigo_empleado,
                    c.comprobante,
                    c.departamento,
                    c.puesto,
                    c.nombre
                ORDER BY c.nombre;", connection);

            command.Parameters.AddWithValue("@idCorte", idCorte);
            return Fill(command);
        }

        public DataTable ObtenerDetalleDeduccionPorCorte(int idCorte)
        {
            using var connection = DBConnection.GetConnection();
            using var command = new SqlCommand(@"
                SELECT
                    cc.idCorte,
                    v.factura,
                    v.fecha,
                    COALESCE(NULLIF(c.codigo_empleado, ''), c.comprobante, '') AS codigoEmpleado,
                    COALESCE(c.nombre, 'Empleado no disponible') AS empleado,
                    COALESCE(c.departamento, '') AS departamento,
                    COALESCE(c.puesto, '') AS puesto,
                    dv.producto_id AS idProducto,
                    i.nombre AS producto,
                    dv.cantidad,
                    dv.precio_unitario,
                    CAST(dv.cantidad * dv.precio_unitario AS DECIMAL(18,2)) AS subtotal
                FROM dbo.CorteConsumo cc
                INNER JOIN dbo.ventas v ON v.idCorte = cc.idCorte
                INNER JOIN dbo.DetalleVenta dv ON dv.factura = v.factura
                INNER JOIN dbo.inventario i ON i.idProducto = dv.producto_id
                LEFT JOIN dbo.cliente c ON c.idCliente = v.cliente_id
                WHERE cc.idCorte = @idCorte
                  AND ISNULL(v.estado_corte, N'Pendiente') <> N'Anulado'
                ORDER BY c.nombre, v.fecha, v.factura, i.nombre;", connection);

            command.Parameters.AddWithValue("@idCorte", idCorte);
            return Fill(command);
        }

        public void CerrarCorte(int idCorte)
        {
            CambiarEstadoCorte(idCorte, "Cerrado");
        }

        public void AnularCorte(int idCorte)
        {
            using var connection = DBConnection.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                string estadoActual = ObtenerEstadoCorte(connection, transaction, idCorte);
                if (estadoActual == "Cerrado")
                    throw new InvalidOperationException("No se puede anular un corte cerrado.");

                using (var command = new SqlCommand(@"
                    UPDATE dbo.ventas
                    SET idCorte = NULL,
                        estado_corte = N'Pendiente',
                        fecha_corte = NULL
                    WHERE idCorte = @idCorte;", connection, transaction))
                {
                    command.Parameters.AddWithValue("@idCorte", idCorte);
                    command.ExecuteNonQuery();
                }

                using (var command = new SqlCommand(@"
                    UPDATE dbo.CorteConsumo
                    SET estado = N'Anulado',
                        totalCorte = 0
                    WHERE idCorte = @idCorte;", connection, transaction))
                {
                    command.Parameters.AddWithValue("@idCorte", idCorte);
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private void CambiarEstadoCorte(int idCorte, string nuevoEstado)
        {
            using var connection = DBConnection.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                string estadoActual = ObtenerEstadoCorte(connection, transaction, idCorte);
                if (estadoActual == "Cerrado")
                    throw new InvalidOperationException("El corte ya esta cerrado.");
                if (estadoActual == "Anulado")
                    throw new InvalidOperationException("No se puede cerrar un corte anulado.");

                using (var command = new SqlCommand(@"
                    UPDATE dbo.CorteConsumo
                    SET estado = @estado
                    WHERE idCorte = @idCorte;", connection, transaction))
                {
                    command.Parameters.AddWithValue("@estado", nuevoEstado);
                    command.Parameters.AddWithValue("@idCorte", idCorte);
                    command.ExecuteNonQuery();
                }

                using (var command = new SqlCommand(@"
                    UPDATE dbo.ventas
                    SET estado_corte = @estadoVenta,
                        fecha_corte = GETDATE()
                    WHERE idCorte = @idCorte;", connection, transaction))
                {
                    command.Parameters.AddWithValue("@estadoVenta", nuevoEstado == "Cerrado" ? "Cerrado" : "Incluido");
                    command.Parameters.AddWithValue("@idCorte", idCorte);
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static string ObtenerEstadoCorte(SqlConnection connection, SqlTransaction transaction, int idCorte)
        {
            using var command = new SqlCommand("SELECT estado FROM dbo.CorteConsumo WHERE idCorte = @idCorte;", connection, transaction);
            command.Parameters.AddWithValue("@idCorte", idCorte);
            object? result = command.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                throw new InvalidOperationException("No se encontro el corte seleccionado.");

            return result.ToString() ?? string.Empty;
        }

        private static DataTable Fill(SqlCommand command)
        {
            var table = new DataTable();
            using var adapter = new SqlDataAdapter(command);
            adapter.Fill(table);
            return table;
        }
    }
}
