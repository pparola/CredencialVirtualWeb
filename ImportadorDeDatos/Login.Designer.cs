namespace ImportadorDeDatos
{
    partial class Login
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.label1 = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            this.iUsuario = new System.Windows.Forms.TextBox();
            this.iPassword = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.cAceptar = new System.Windows.Forms.Button();
            this.cCancelar = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(191, 40);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(50, 15);
            this.label1.TabIndex = 0;
            this.label1.Text = "Usuario:";
            // 
            // panel1
            // 
            this.panel1.BackgroundImage = global::ImportadorDeDatos.Properties.Resources.Escudo_Vicentinos;
            this.panel1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.panel1.Location = new System.Drawing.Point(12, 12);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(157, 147);
            this.panel1.TabIndex = 1;
            // 
            // iUsuario
            // 
            this.iUsuario.Location = new System.Drawing.Point(257, 37);
            this.iUsuario.Name = "iUsuario";
            this.iUsuario.Size = new System.Drawing.Size(261, 23);
            this.iUsuario.TabIndex = 2;
            // 
            // iPassword
            // 
            this.iPassword.Location = new System.Drawing.Point(257, 66);
            this.iPassword.Name = "iPassword";
            this.iPassword.PasswordChar = '*';
            this.iPassword.Size = new System.Drawing.Size(261, 23);
            this.iPassword.TabIndex = 4;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(191, 69);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(57, 15);
            this.label2.TabIndex = 3;
            this.label2.Text = "Password";
            // 
            // cAceptar
            // 
            this.cAceptar.Location = new System.Drawing.Point(315, 131);
            this.cAceptar.Name = "cAceptar";
            this.cAceptar.Size = new System.Drawing.Size(98, 28);
            this.cAceptar.TabIndex = 5;
            this.cAceptar.Text = "Aceptar";
            this.cAceptar.UseVisualStyleBackColor = true;
            this.cAceptar.Click += new System.EventHandler(this.cAceptar_Click);
            // 
            // cCancelar
            // 
            this.cCancelar.Location = new System.Drawing.Point(420, 131);
            this.cCancelar.Name = "cCancelar";
            this.cCancelar.Size = new System.Drawing.Size(98, 28);
            this.cCancelar.TabIndex = 6;
            this.cCancelar.Text = "Cancelar";
            this.cCancelar.UseVisualStyleBackColor = true;
            // 
            // Login
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(539, 173);
            this.Controls.Add(this.cCancelar);
            this.Controls.Add(this.cAceptar);
            this.Controls.Add(this.iPassword);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.iUsuario);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.label1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.HelpButton = true;
            this.Name = "Login";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Ingreso al Sistema";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Label label1;
        private Panel panel1;
        private TextBox iUsuario;
        private TextBox iPassword;
        private Label label2;
        private Button cAceptar;
        private Button cCancelar;
    }
}