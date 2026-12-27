using Microsoft.JSInterop;

namespace CredencialVirtualWeb.Services
{
    public interface IVariablesServicio
    {
        public Task Guardar(string Variable, string Valor);
        public Task<string?> Leer(string Variable);

    }

    public class VariablesServicio: IVariablesServicio
    {
        IJSRuntime _jsRuntime;


        public VariablesServicio(IJSRuntime jSRuntime)
        {
            _jsRuntime = jSRuntime;
        }

        public async Task Guardar(string Variable, string Valor )
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", Variable, Valor);
        }

        public async Task<string?> Leer( string Variable)
        {
            string respuesta = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", Variable);
            return respuesta;
        }

    }
}
