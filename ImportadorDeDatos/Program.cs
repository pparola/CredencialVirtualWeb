using CredencialVirtualWeb.Shared;
using ImportadorDeDatos.Servicios;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;



namespace ImportadorDeDatos
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>


        [STAThread]
        static void Main()
        {

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            var services = new ServiceCollection();
            ConfigureServices(services);

            using (ServiceProvider serviceProvider = services.BuildServiceProvider())
            {
                var login = serviceProvider.GetRequiredService<Login>();
                Application.Run(login);
            }

        }


        private static void ConfigureServices(ServiceCollection services)
        {

            services.AddScoped<Login>();
            services.AddScoped<IUsuariosServicio, UsuariosServicio>();
            services.AddSingleton<Seteos>();

        }


    }
}