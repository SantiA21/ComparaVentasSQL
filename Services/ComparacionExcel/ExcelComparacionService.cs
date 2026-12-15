using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CinetCore.Services.ComparacionExcel
{
    public class ExcelComparacionService
    {
        public IEnumerable<(string IdUnico, string Importe, string Fecha, string CAE)> LeerExcel(string path)
        {
            using var wb = new XLWorkbook(path);
            var hoja = wb.Worksheet(1);

            var colIndexMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in hoja.Row(1).CellsUsed())
                colIndexMap.TryAdd(c.GetString().Trim(), c.Address.ColumnNumber); // tolera encabezados duplicados

            // Los encabezados se escribían con mojibake ("EmisiÃ³n") porque el .cs se guardó
            // con doble codificación. Se aceptan ambas variantes para no romper planillas existentes.
            string colId = BuscarColumna(colIndexMap, "ID Unico");
            string colImporte = BuscarColumna(colIndexMap, "ARCA");
            string colFecha = BuscarColumna(colIndexMap, "Primera fecha: Fecha de Emisi\u00f3n", "Primera fecha: Fecha de Emisi\u00c3\u00b3n");
            string colCae = BuscarColumna(colIndexMap, "Suma de C\u00f3d. Autorizaci\u00f3n", "Suma de C\u00c3\u00b3d. Autorizaci\u00c3\u00b3n");

            int fila = 2;
            while (!hoja.Cell(fila, colIndexMap[colId]).IsEmpty())
            {
                yield return (
                    hoja.Cell(fila, colIndexMap[colId]).GetString().Trim(),
                    hoja.Cell(fila, colIndexMap[colImporte]).GetString().Trim(),
                    hoja.Cell(fila, colIndexMap[colFecha]).GetString().Trim(),
                    hoja.Cell(fila, colIndexMap[colCae]).GetString().Trim()
                );
                fila++;
            }
        }

        private static string BuscarColumna(Dictionary<string, int> mapa, params string[] candidatos)
        {
            foreach (var c in candidatos)
                if (mapa.ContainsKey(c))
                    return c;
            throw new Exception($"No se encontró la columna '{candidatos[0]}' en el Excel.");
        }
    }
}

