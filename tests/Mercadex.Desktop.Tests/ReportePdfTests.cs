using System.IO;
using Mercadex.Desktop.App.Services;
using Xunit;

namespace Mercadex.Desktop.Tests;

/// <summary>PDF de los reportes en tabla.</summary>
public sealed class ReportePdfTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void El_pdf_se_genera_vertical_u_horizontal_y_con_cualquier_pie(bool soloPagina, bool horizontal)
    {
        var reporte = new Reporte
        {
            Titulo = "Detalle de cobros diarios",
            Filtros = "Del día 03/11/2026",
            Resumen = new() { "Total recaudado: BOB 71,00 (1 recibo)", "Efectivo: BOB 71,00" },
            PieSoloPagina = soloPagina,
            Horizontal = horizontal,
            Columnas = new() { new("Fecha", 1), new("Recibo", 0.7, Derecha: true), new("Detalle", 2.5), new("Monto Bs", 1, Derecha: true, Numero: true) },
            Filas = Enumerable.Range(1, 120)
                .Select(n => new FilaReporte(new[] { "03/11/2026", n.ToString(), "APORTE MENSUAL NOV/2026", "71,00" }))
                .Prepend(new FilaReporte(new[] { "ESTADO: VIGENTE", "", "", "" }, Grupo: true))
                .ToList()
        };

        var ruta = Path.Combine(Path.GetTempPath(), $"reporte-{Guid.NewGuid():N}.pdf");
        try
        {
            ReportePdfService.EscribirPdf(ruta, reporte);
            Assert.True(new FileInfo(ruta).Length > 1000);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Cada_reporte_lleva_la_fecha_y_hora_en_que_se_genero()
    {
        var r = new Reporte { Titulo = "Deudores", Generado = new DateTime(2026, 11, 27, 17, 5, 0) };

        Assert.Equal("Fecha: 27/11/2026   Hora: 17:05", r.FechaHora);
        Assert.True((DateTime.Now - new Reporte().Generado).TotalMinutes < 1);
    }

    [Fact]
    public void El_excel_termina_con_la_hora_de_generacion()
    {
        var r = new Reporte
        {
            Titulo = "Deudores",
            Generado = new DateTime(2026, 11, 27, 17, 5, 0),
            Columnas = new() { new("Caseta", 1), new("Total Bs", 1, Derecha: true, Numero: true) },
            Filas = new() { new FilaReporte(new[] { "26", "191,00" }) }
        };
        var ruta = Path.Combine(Path.GetTempPath(), $"reporte-{Guid.NewGuid():N}.xlsx");
        try
        {
            ReportePdfService.EscribirExcel(ruta, r);
            using var zip = System.IO.Compression.ZipFile.OpenRead(ruta);
            var hoja = zip.Entries.First(e => e.FullName.Contains("sheet1"));
            using var lector = new StreamReader(hoja.Open());
            Assert.Contains("Generado el 27/11/2026 a las 17:05", lector.ReadToEnd());
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
