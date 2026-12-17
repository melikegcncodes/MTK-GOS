namespace MTKGOS.WinForms
{
    partial class MainForm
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
            panelControl1 = new DevExpress.XtraEditors.PanelControl();
            pnlNavigation = new DevExpress.XtraEditors.PanelControl();
            pnlHeader = new DevExpress.XtraEditors.PanelControl();
            pnlContent = new DevExpress.XtraEditors.PanelControl();
            lblBrand = new DevExpress.XtraEditors.LabelControl();
            lblPageTitle = new DevExpress.XtraEditors.LabelControl();
            lblTagline = new DevExpress.XtraEditors.LabelControl();
            btnDashboard = new DevExpress.XtraEditors.SimpleButton();
            btnParts = new DevExpress.XtraEditors.SimpleButton();
            btnCompatibility = new DevExpress.XtraEditors.SimpleButton();
            btnStockMovements = new DevExpress.XtraEditors.SimpleButton();
            btnSales = new DevExpress.XtraEditors.SimpleButton();
            btnCustomers = new DevExpress.XtraEditors.SimpleButton();
            btnSuppliers = new DevExpress.XtraEditors.SimpleButton();
            btnAiAssistant = new DevExpress.XtraEditors.SimpleButton();
            ((System.ComponentModel.ISupportInitialize)panelControl1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)pnlNavigation).BeginInit();
            pnlNavigation.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pnlHeader).BeginInit();
            pnlHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pnlContent).BeginInit();
            SuspendLayout();
            // 
            // panelControl1
            // 
            panelControl1.Location = new Point(772, 281);
            panelControl1.Name = "panelControl1";
            panelControl1.Size = new Size(8, 8);
            panelControl1.TabIndex = 0;
            // 
            // pnlNavigation
            // 
            pnlNavigation.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            pnlNavigation.Controls.Add(btnAiAssistant);
            pnlNavigation.Controls.Add(btnSuppliers);
            pnlNavigation.Controls.Add(btnCustomers);
            pnlNavigation.Controls.Add(btnSales);
            pnlNavigation.Controls.Add(btnStockMovements);
            pnlNavigation.Controls.Add(btnCompatibility);
            pnlNavigation.Controls.Add(btnParts);
            pnlNavigation.Controls.Add(btnDashboard);
            pnlNavigation.Controls.Add(lblTagline);
            pnlNavigation.Controls.Add(lblBrand);
            pnlNavigation.Dock = DockStyle.Left;
            pnlNavigation.Location = new Point(0, 0);
            pnlNavigation.Name = "pnlNavigation";
            pnlNavigation.Size = new Size(220, 823);
            pnlNavigation.TabIndex = 1;
            // 
            // pnlHeader
            // 
            pnlHeader.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            pnlHeader.Controls.Add(lblPageTitle);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(220, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(1246, 72);
            pnlHeader.TabIndex = 2;
            // 
            // pnlContent
            // 
            pnlContent.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            pnlContent.Dock = DockStyle.Fill;
            pnlContent.Location = new Point(220, 72);
            pnlContent.Name = "pnlContent";
            pnlContent.Size = new Size(1246, 751);
            pnlContent.TabIndex = 3;
            // 
            // lblBrand
            // 
            lblBrand.Appearance.Font = new Font("Segoe UI", 20F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblBrand.Appearance.Options.UseFont = true;
            lblBrand.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
            lblBrand.Location = new Point(24, 24);
            lblBrand.Name = "lblBrand";
            lblBrand.Size = new Size(180, 40);
            lblBrand.TabIndex = 0;
            lblBrand.Text = "MTK-GOS";
            // 
            // lblPageTitle
            // 
            lblPageTitle.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblPageTitle.Appearance.Options.UseFont = true;
            lblPageTitle.Location = new Point(24, 22);
            lblPageTitle.Name = "lblPageTitle";
            lblPageTitle.Size = new Size(131, 32);
            lblPageTitle.TabIndex = 0;
            lblPageTitle.Text = "Genel Bakış";
            // 
            // lblTagline
            // 
            lblTagline.Appearance.Font = new Font("Microsoft Sans Serif", 8.25F);
            lblTagline.Appearance.Options.UseFont = true;
            lblTagline.Location = new Point(24, 72);
            lblTagline.Name = "lblTagline";
            lblTagline.Size = new Size(130, 13);
            lblTagline.TabIndex = 1;
            lblTagline.Text = "YEDEK PARÇA YÖNETİMİ";
            // 
            // btnDashboard
            // 
            btnDashboard.Appearance.Font = new Font("Segoe UI", 10F);
            btnDashboard.Appearance.Options.UseFont = true;
            btnDashboard.Location = new Point(12, 112);
            btnDashboard.Name = "btnDashboard";
            btnDashboard.Size = new Size(196, 40);
            btnDashboard.TabIndex = 2;
            btnDashboard.Text = "Genel Bakış";
            // 
            // btnParts
            // 
            btnParts.Location = new Point(12, 160);
            btnParts.Name = "btnParts";
            btnParts.Size = new Size(196, 40);
            btnParts.TabIndex = 0;
            btnParts.Text = "Parça Kataloğu";
            // 
            // btnCompatibility
            // 
            btnCompatibility.Location = new Point(12, 208);
            btnCompatibility.Name = "btnCompatibility";
            btnCompatibility.Size = new Size(196, 40);
            btnCompatibility.TabIndex = 3;
            btnCompatibility.Text = "\tAraç Uyumluluğu";
            // 
            // btnStockMovements
            // 
            btnStockMovements.Location = new Point(12, 256);
            btnStockMovements.Name = "btnStockMovements";
            btnStockMovements.Size = new Size(196, 40);
            btnStockMovements.TabIndex = 4;
            btnStockMovements.Text = "Stok Hareketleri";
            // 
            // btnSales
            // 
            btnSales.Location = new Point(12, 304);
            btnSales.Name = "btnSales";
            btnSales.Size = new Size(196, 40);
            btnSales.TabIndex = 5;
            btnSales.Text = "\tSatışlar";
            // 
            // btnCustomers
            // 
            btnCustomers.Location = new Point(12, 352);
            btnCustomers.Name = "btnCustomers";
            btnCustomers.Size = new Size(196, 40);
            btnCustomers.TabIndex = 6;
            btnCustomers.Text = "Müşteriler";
            // 
            // btnSuppliers
            // 
            btnSuppliers.Location = new Point(12, 400);
            btnSuppliers.Name = "btnSuppliers";
            btnSuppliers.Size = new Size(196, 40);
            btnSuppliers.TabIndex = 7;
            btnSuppliers.Text = "Tedarikçiler";
            // 
            // btnAiAssistant
            // 
            btnAiAssistant.Location = new Point(12, 448);
            btnAiAssistant.Name = "btnAiAssistant";
            btnAiAssistant.Size = new Size(196, 40);
            btnAiAssistant.TabIndex = 8;
            btnAiAssistant.Text = "\tYapay Zekâ Asistanı";
            // 
            // MainForm
            // 
            Appearance.Options.UseFont = true;
            AutoScaleDimensions = new SizeF(8F, 19F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1466, 823);
            Controls.Add(pnlContent);
            Controls.Add(pnlHeader);
            Controls.Add(pnlNavigation);
            Controls.Add(panelControl1);
            Font = new Font("Segoe UI", 10.125F, FontStyle.Regular, GraphicsUnit.Point, 0);
            Margin = new Padding(4);
            MinimumSize = new Size(1468, 855);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "MTK-GOS · Araç Yedek Parça Yönetimi";
            ((System.ComponentModel.ISupportInitialize)panelControl1).EndInit();
            ((System.ComponentModel.ISupportInitialize)pnlNavigation).EndInit();
            pnlNavigation.ResumeLayout(false);
            pnlNavigation.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pnlHeader).EndInit();
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pnlContent).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private DevExpress.XtraEditors.PanelControl panelControl1;
        private DevExpress.XtraEditors.PanelControl pnlNavigation;
        private DevExpress.XtraEditors.PanelControl pnlHeader;
        private DevExpress.XtraEditors.PanelControl pnlContent;
        private DevExpress.XtraEditors.LabelControl lblTagline;
        private DevExpress.XtraEditors.LabelControl lblBrand;
        private DevExpress.XtraEditors.LabelControl lblPageTitle;
        private DevExpress.XtraEditors.SimpleButton btnDashboard;
        private DevExpress.XtraEditors.SimpleButton btnAiAssistant;
        private DevExpress.XtraEditors.SimpleButton btnSuppliers;
        private DevExpress.XtraEditors.SimpleButton btnCustomers;
        private DevExpress.XtraEditors.SimpleButton btnSales;
        private DevExpress.XtraEditors.SimpleButton btnStockMovements;
        private DevExpress.XtraEditors.SimpleButton btnCompatibility;
        private DevExpress.XtraEditors.SimpleButton btnParts;
    }
}
