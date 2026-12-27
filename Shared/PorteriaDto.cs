using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CredencialVirtualWeb.Shared;

public class PorteriaDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string UltimoPeriodoCobrado { get; set; } = string.Empty;
    public string FormaDePago { get; set; } = string.Empty;
    public string Acceso { get; set; } = string.Empty;
    public string Actividades { get; set; } = string.Empty;

    public PorteriaDto(List<CamposDto> datos)
    {
        foreach(var campos in datos)
        {
            if (campos.Atributo == "Apellido y Nombre") Nombre = campos.Valor.Replace(",","").ToUpper();
            if (campos.Atributo == "Estado") Estado = campos.Valor.ToUpper();
            if (campos.Atributo == "Categoría") Categoria = campos.Valor.ToUpper();
            if (campos.Atributo == "Ultimo Período Cobrado") UltimoPeriodoCobrado = campos.Valor.ToUpper();
            if (campos.Atributo == "Forma de Pago") FormaDePago = campos.Valor.ToUpper();
            if (campos.Atributo == "Acceso") Acceso = campos.Valor.ToUpper();
            if (campos.Atributo == "Actividades") Actividades = campos.Valor.ToUpper();
        }
    }

    public PorteriaDto(string Nombre)
    {
        this.Nombre = Nombre.ToUpper();
        this.Estado = "ENTRENADOR";
        this.Categoria = "ENTRENADOR";
        this.UltimoPeriodoCobrado = "SIN-CARGO";
        this.FormaDePago = "SIN-CARGO";
        this.Acceso = "AUTORIZADO";
        this.Actividades = "ENTRENADOR";
    }
    public PorteriaDto()
    {
        this.Nombre = "ERROR DE LECTURA EN SISTEMA";
        this.Estado = "-";
        this.Categoria = "-";
        this.UltimoPeriodoCobrado = "-";
        this.FormaDePago = "-";
        this.Acceso = "NO AUTORIZADO";
        this.Actividades = "-";
    }

}

