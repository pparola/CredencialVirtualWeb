using CredencialVirtualWeb.Shared;
using ImportadorDeDatos.Servicios;

namespace ImportadorDeDatos
{

    public partial class Login : Form
    {
        private readonly IUsuariosServicio _usuariosServicio;

        public Login(IUsuariosServicio usuariosServicio)
        {
            InitializeComponent();
            _usuariosServicio = usuariosServicio;
        }

        private void cAceptar_Click(object sender, EventArgs e)
        {

            

            Usuario? usuario = _usuariosServicio.Leer(this.iUsuario.Text.ToLower()).Result;
            if(usuario == null)
            {
                MessageBox.Show("Usuario o Password Incorrecto!");
                return;
            }

            if(usuario.Password != this.iPassword.Text.ToLower())
            {
                MessageBox.Show("Usuario o Password Incorrecto!");
                return;
            }

            MessageBox.Show("Ingresaste!");

        }

     }
}