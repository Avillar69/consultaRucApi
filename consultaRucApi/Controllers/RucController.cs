using Microsoft.AspNetCore.Mvc;
using Microsoft.Playwright;
using HtmlAgilityPack;

[ApiController]
[Route("api/[controller]")]
public class RucController : ControllerBase
{
    [HttpGet("{ruc}")]
    public async Task<IActionResult> ConsultarRUC(string ruc)
    {
        try
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = false
            });

            var page = await browser.NewPageAsync();

            await page.GotoAsync("https://e-consultaruc.sunat.gob.pe/cl-ti-itmrconsruc/FrameCriterioBusquedaWeb.jsp",
                                 new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            await page.FillAsync("#txtRuc", ruc);
            await page.ClickAsync("#btnAceptar");
            await page.WaitForSelectorAsync(".list-group");

            var htmlContent = await page.InnerHTMLAsync(".list-group");

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);

            string GetText(string label)
            {
                var node = doc.DocumentNode.SelectSingleNode($"//h4[contains(text(),'{label}')]/ancestor::div[contains(@class,'list-group-item')]//div[2]/*");
                return node?.InnerText.Trim() ?? "-";
            }

            var tablaActividades = doc.DocumentNode.SelectSingleNode("//h4[contains(text(),'Actividad(es) Económica(s)')]/ancestor::div[contains(@class,'list-group-item')]//table/tbody");
            var actividades = new List<string>();
            if (tablaActividades != null)
            {
                foreach (var tr in tablaActividades.SelectNodes("tr"))
                {
                    var texto = tr.InnerText.Trim();
                    if (!string.IsNullOrEmpty(texto))
                        actividades.Add(texto);
                }
            }

            var resultado = new
            {
                NumeroRUC = GetText("Número de RUC:"),
                NombreComercial = GetText("Nombre Comercial:"),
                TipoContribuyente = GetText("Tipo Contribuyente:"),
                FechaInscripcion = GetText("Fecha de Inscripción:"),
                FechaInicioActividades = GetText("Fecha de Inicio de Actividades:"),
                EstadoContribuyente = GetText("Estado del Contribuyente:"),
                CondicionContribuyente = GetText("Condición del Contribuyente:"),
                DomicilioFiscal = GetText("Domicilio Fiscal:"),
                SistemaEmisionComprobante = GetText("Sistema Emisión de Comprobante:"),
                ActividadComercioExterior = GetText("Actividad Comercio Exterior:"),
                SistemaContabilidad = GetText("Sistema Contabilidad:"),
                ActividadesEconomicas = actividades,
                ComprobantesPago = GetText("Comprobantes de Pago"),
                SistemaEmisionElectronica = GetText("Sistema de Emisión Electrónica:"),
                EmisorElectronicoDesde = GetText("Emisor electrónico desde:"),
                ComprobantesElectronicos = GetText("Comprobantes Electrónicos:"),
                AfiliadoPLE = GetText("Afiliado al PLE desde:"),
                Padrones = GetText("Padrones:")
            };

            return Ok(resultado);
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                error = "Error consultando SUNAT",
                detalle = ex.Message
            });
        }
    }
}
